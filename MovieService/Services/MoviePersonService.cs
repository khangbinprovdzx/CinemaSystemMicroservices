using MovieService.DTOs.Common;
using MovieService.DTOs.MoviePerson;
using MovieService.Models;
using MovieService.Repositories.Interfaces;
using MovieService.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace MovieService.Services
{
    public class MoviePersonService : IMoviePersonService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<MoviePersonService> _logger;

        public MoviePersonService(
            IUnitOfWork unitOfWork,
            ILogger<MoviePersonService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        /// <summary>
        /// Helper: Lấy danh sách người trong phim
        /// </summary>
        public async Task<ApiResponseDto<List<MoviePersonDto>>> GetPersonsByMovieAsync(int movieId)
        {
            try
            {
                _logger.LogInformation("Getting persons for movie: {MovieId}", movieId);

                // Kiểm tra phim có tồn tại không
                var movie = await _unitOfWork.Movies.GetByIdAsync(movieId);
                if (movie == null || movie.IsDeleted)
                {
                    _logger.LogWarning("Movie not found: {MovieId}", movieId);
                    return new ApiResponseDto<List<MoviePersonDto>>
                    {
                        Success = false,
                        Message = "Movie not found",
                        Errors = new List<string> { $"Movie with ID {movieId} does not exist" }
                    };
                }

                var moviePersons = await _unitOfWork.MoviePersons.GetPersonsByMovieIdAsync(movieId);

                var personDtos = moviePersons.Select(mp => new MoviePersonDto
                {
                    PersonId = mp.PersonId,
                    Name = mp.Person.Name,
                    PhotoUrl = mp.Person.PhotoUrl,
                    Role = mp.Role,
                    CharacterName = mp.CharacterName,
                    DisplayOrder = mp.DisplayOrder
                }).ToList();

                _logger.LogInformation("Retrieved {Count} persons for movie: {MovieId}", personDtos.Count, movieId);

                return new ApiResponseDto<List<MoviePersonDto>>
                {
                    Success = true,
                    Message = "Persons retrieved successfully",
                    Data = personDtos
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting persons for movie: {MovieId}", movieId);
                return new ApiResponseDto<List<MoviePersonDto>>
                {
                    Success = false,
                    Message = "An error occurred while retrieving persons",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// API #42: Thêm người vào phim (cast/crew)
        /// </summary>
        public async Task<ApiResponseDto<MoviePersonDto>> AddPersonToMovieAsync(int movieId, AddMoviePersonDto addDto)
        {
            try
            {
                _logger.LogInformation("Adding person {PersonId} with role {Role} to movie {MovieId}", 
                    addDto.PersonId, addDto.Role, movieId);

                // Kiểm tra phim có tồn tại không
                var movie = await _unitOfWork.Movies.GetByIdAsync(movieId);
                if (movie == null || movie.IsDeleted)
                {
                    _logger.LogWarning("Movie not found: {MovieId}", movieId);
                    return new ApiResponseDto<MoviePersonDto>
                    {
                        Success = false,
                        Message = "Movie not found",
                        Errors = new List<string> { $"Movie with ID {movieId} does not exist" }
                    };
                }

                // Kiểm tra person có tồn tại không
                var person = await _unitOfWork.Persons.GetByIdAsync(addDto.PersonId);
                if (person == null || person.IsDeleted)
                {
                    _logger.LogWarning("Person not found: {PersonId}", addDto.PersonId);
                    return new ApiResponseDto<MoviePersonDto>
                    {
                        Success = false,
                        Message = "Person not found",
                        Errors = new List<string> { $"Person with ID {addDto.PersonId} does not exist" }
                    };
                }

                // Kiểm tra xem người này đã có vai trò này trong phim chưa
                var existingMoviePerson = await _unitOfWork.MoviePersons.GetMoviePersonAsync(
                    movieId, addDto.PersonId, addDto.Role);

                if (existingMoviePerson != null)
                {
                    _logger.LogWarning("Person {PersonId} already has role {Role} in movie {MovieId}", 
                        addDto.PersonId, addDto.Role, movieId);
                    return new ApiResponseDto<MoviePersonDto>
                    {
                        Success = false,
                        Message = "Person already has this role in the movie",
                        Errors = new List<string> 
                        { 
                            $"{person.Name} already has the role '{addDto.Role}' in this movie" 
                        }
                    };
                }

                // Nếu là Actor thì bắt buộc phải có CharacterName
                if (addDto.Role == "Actor" && string.IsNullOrWhiteSpace(addDto.CharacterName))
                {
                    _logger.LogWarning("Character name is required for Actor role");
                    return new ApiResponseDto<MoviePersonDto>
                    {
                        Success = false,
                        Message = "Character name is required for Actor role",
                        Errors = new List<string> { "Please provide a character name for the actor" }
                    };
                }

                // Thêm người vào phim
                var moviePerson = new MoviePerson
                {
                    MovieId = movieId,
                    PersonId = addDto.PersonId,
                    Role = addDto.Role,
                    CharacterName = addDto.CharacterName,
                    DisplayOrder = addDto.DisplayOrder
                };

                await _unitOfWork.MoviePersons.AddAsync(moviePerson);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Successfully added person {PersonId} with role {Role} to movie {MovieId}", 
                    addDto.PersonId, addDto.Role, movieId);

                var moviePersonDto = new MoviePersonDto
                {
                    PersonId = person.PersonId,
                    Name = person.Name,
                    PhotoUrl = person.PhotoUrl,
                    Role = moviePerson.Role,
                    CharacterName = moviePerson.CharacterName,
                    DisplayOrder = moviePerson.DisplayOrder
                };

                return new ApiResponseDto<MoviePersonDto>
                {
                    Success = true,
                    Message = $"Successfully added {person.Name} as {addDto.Role} to the movie",
                    Data = moviePersonDto
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding person {PersonId} to movie {MovieId}", addDto.PersonId, movieId);
                return new ApiResponseDto<MoviePersonDto>
                {
                    Success = false,
                    Message = "An error occurred while adding person to movie",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// API #43: Cập nhật vai trò của người trong phim
        /// </summary>
        public async Task<ApiResponseDto<MoviePersonDto>> UpdateMoviePersonAsync(
            int movieId, 
            int personId, 
            UpdateMoviePersonDto updateDto)
        {
            try
            {
                _logger.LogInformation("Updating person {PersonId} in movie {MovieId} to role {Role}", 
                    personId, movieId, updateDto.Role);

                // Kiểm tra phim có tồn tại không
                var movie = await _unitOfWork.Movies.GetByIdAsync(movieId);
                if (movie == null || movie.IsDeleted)
                {
                    _logger.LogWarning("Movie not found: {MovieId}", movieId);
                    return new ApiResponseDto<MoviePersonDto>
                    {
                        Success = false,
                        Message = "Movie not found",
                        Errors = new List<string> { $"Movie with ID {movieId} does not exist" }
                    };
                }

                // Kiểm tra person có tồn tại không
                var person = await _unitOfWork.Persons.GetByIdAsync(personId);
                if (person == null || person.IsDeleted)
                {
                    _logger.LogWarning("Person not found: {PersonId}", personId);
                    return new ApiResponseDto<MoviePersonDto>
                    {
                        Success = false,
                        Message = "Person not found",
                        Errors = new List<string> { $"Person with ID {personId} does not exist" }
                    };
                }

                // Tìm MoviePerson hiện tại (tìm theo movieId và personId, bất kể role)
                var moviePersonList = await _unitOfWork.MoviePersons
                    .FindAsync(mp => mp.MovieId == movieId && mp.PersonId == personId);

                var existingMoviePerson = moviePersonList.FirstOrDefault();

                if (existingMoviePerson == null)
                {
                    _logger.LogWarning("Person {PersonId} is not associated with movie {MovieId}", 
                        personId, movieId);
                    return new ApiResponseDto<MoviePersonDto>
                    {
                        Success = false,
                        Message = "Person is not associated with this movie",
                        Errors = new List<string> 
                        { 
                            $"{person.Name} is not currently in this movie" 
                        }
                    };
                }

                // Nếu là Actor thì bắt buộc phải có CharacterName
                if (updateDto.Role == "Actor" && string.IsNullOrWhiteSpace(updateDto.CharacterName))
                {
                    _logger.LogWarning("Character name is required for Actor role");
                    return new ApiResponseDto<MoviePersonDto>
                    {
                        Success = false,
                        Message = "Character name is required for Actor role",
                        Errors = new List<string> { "Please provide a character name for the actor" }
                    };
                }

                // Nếu đổi role (Role là part of key nên phải xóa và tạo lại)
                if (existingMoviePerson.Role != updateDto.Role)
                {
                    _logger.LogInformation("Role changed from {OldRole} to {NewRole}, need to recreate record", 
                        existingMoviePerson.Role, updateDto.Role);

                    // Kiểm tra role mới có trùng không
                    var duplicateCheck = await _unitOfWork.MoviePersons.GetMoviePersonAsync(
                        movieId, personId, updateDto.Role);

                    if (duplicateCheck != null)
                    {
                        _logger.LogWarning("Person {PersonId} already has role {Role} in movie {MovieId}", 
                            personId, updateDto.Role, movieId);
                        return new ApiResponseDto<MoviePersonDto>
                        {
                            Success = false,
                            Message = "Person already has this role in the movie",
                            Errors = new List<string> 
                            { 
                                $"{person.Name} already has the role '{updateDto.Role}' in this movie" 
                            }
                        };
                    }

                    // Xóa record cũ
                    _unitOfWork.MoviePersons.Delete(existingMoviePerson);
                    await _unitOfWork.SaveChangesAsync();

                    // Tạo record mới với role mới
                    var newMoviePerson = new MoviePerson
                    {
                        MovieId = movieId,
                        PersonId = personId,
                        Role = updateDto.Role,
                        CharacterName = updateDto.CharacterName,
                        DisplayOrder = updateDto.DisplayOrder
                    };

                    await _unitOfWork.MoviePersons.AddAsync(newMoviePerson);
                    await _unitOfWork.SaveChangesAsync();

                    _logger.LogInformation("Successfully recreated person {PersonId} with new role {Role} in movie {MovieId}", 
                        personId, updateDto.Role, movieId);

                    var moviePersonDto = new MoviePersonDto
                    {
                        PersonId = person.PersonId,
                        Name = person.Name,
                        PhotoUrl = person.PhotoUrl,
                        Role = newMoviePerson.Role,
                        CharacterName = newMoviePerson.CharacterName,
                        DisplayOrder = newMoviePerson.DisplayOrder
                    };

                    return new ApiResponseDto<MoviePersonDto>
                    {
                        Success = true,
                        Message = "Movie person updated successfully (role changed)",
                        Data = moviePersonDto
                    };
                }
                else
                {
                    // Chỉ update CharacterName và DisplayOrder (không đổi role)
                    existingMoviePerson.CharacterName = updateDto.CharacterName;
                    existingMoviePerson.DisplayOrder = updateDto.DisplayOrder;

                    _unitOfWork.MoviePersons.Update(existingMoviePerson);
                    await _unitOfWork.SaveChangesAsync();

                    _logger.LogInformation("Successfully updated person {PersonId} in movie {MovieId}", 
                        personId, movieId);

                    var moviePersonDto = new MoviePersonDto
                    {
                        PersonId = person.PersonId,
                        Name = person.Name,
                        PhotoUrl = person.PhotoUrl,
                        Role = existingMoviePerson.Role,
                        CharacterName = existingMoviePerson.CharacterName,
                        DisplayOrder = existingMoviePerson.DisplayOrder
                    };

                    return new ApiResponseDto<MoviePersonDto>
                    {
                        Success = true,
                        Message = "Movie person updated successfully",
                        Data = moviePersonDto
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating person {PersonId} in movie {MovieId}", personId, movieId);
                return new ApiResponseDto<MoviePersonDto>
                {
                    Success = false,
                    Message = "An error occurred while updating movie person",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// API #44: Xóa người khỏi phim
        /// </summary>
        public async Task<ApiResponseDto<bool>> RemovePersonFromMovieAsync(int movieId, int personId, string role)
        {
            try
            {
                _logger.LogInformation("Removing person {PersonId} with role {Role} from movie {MovieId}", 
                    personId, role, movieId);

                // Kiểm tra phim có tồn tại không
                var movie = await _unitOfWork.Movies.GetByIdAsync(movieId);
                if (movie == null || movie.IsDeleted)
                {
                    _logger.LogWarning("Movie not found: {MovieId}", movieId);
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Movie not found",
                        Errors = new List<string> { $"Movie with ID {movieId} does not exist" }
                    };
                }

                // Kiểm tra person có tồn tại không
                var person = await _unitOfWork.Persons.GetByIdAsync(personId);
                if (person == null)
                {
                    _logger.LogWarning("Person not found: {PersonId}", personId);
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Person not found",
                        Errors = new List<string> { $"Person with ID {personId} does not exist" }
                    };
                }

                // Kiểm tra MoviePerson có tồn tại không
                var moviePerson = await _unitOfWork.MoviePersons.GetMoviePersonAsync(movieId, personId, role);

                if (moviePerson == null)
                {
                    _logger.LogWarning("Person {PersonId} with role {Role} is not in movie {MovieId}", 
                        personId, role, movieId);
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Person with this role is not in the movie",
                        Errors = new List<string> 
                        { 
                            $"{person.Name} does not have the role '{role}' in this movie" 
                        }
                    };
                }

                // Xóa mối quan hệ MoviePerson
                await _unitOfWork.MoviePersons.DeleteByMovieAndPersonAsync(movieId, personId, role);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Successfully removed person {PersonId} with role {Role} from movie {MovieId}", 
                    personId, role, movieId);

                return new ApiResponseDto<bool>
                {
                    Success = true,
                    Message = $"Successfully removed {person.Name} ({role}) from the movie",
                    Data = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing person {PersonId} from movie {MovieId}", personId, movieId);
                return new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "An error occurred while removing person from movie",
                    Errors = new List<string> { ex.Message }
                };
            }
        }
    }
}