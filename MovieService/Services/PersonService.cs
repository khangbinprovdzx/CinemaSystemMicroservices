using MovieService.DTOs.Common;
using MovieService.DTOs.Person;
using MovieService.Models;
using MovieService.Repositories.Interfaces;
using MovieService.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace MovieService.Services
{
    public class PersonService : IPersonService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<PersonService> _logger;

        public PersonService(
            IUnitOfWork unitOfWork,
            ILogger<PersonService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<ApiResponseDto<PersonDetailDto>> CreatePersonAsync(CreatePersonDto createDto)
        {
            try
            {
                _logger.LogInformation("Creating new person: {Name}", createDto.Name);

                var person = new Person
                {
                    Name = createDto.Name,
                    Bio = createDto.Bio,
                    PhotoUrl = createDto.PhotoUrl,
                    DateOfBirth = createDto.DateOfBirth.HasValue
                        ? DateTime.SpecifyKind(createDto.DateOfBirth.Value, DateTimeKind.Utc)
                        : (DateTime?)null,
                    Nationality = createDto.Nationality,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };

                await _unitOfWork.Persons.AddAsync(person);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Person created successfully: {PersonId} - {Name}", person.PersonId, person.Name);

                var personDetailDto = new PersonDetailDto
                {
                    PersonId = person.PersonId,
                    Name = person.Name,
                    Bio = person.Bio,
                    PhotoUrl = person.PhotoUrl,
                    DateOfBirth = person.DateOfBirth,
                    Nationality = person.Nationality,
                    Movies = new List<PersonMovieDto>()
                };

                return new ApiResponseDto<PersonDetailDto>
                {
                    Success = true,
                    Message = "Person created successfully",
                    Data = personDetailDto
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating person: {Name}", createDto.Name);
                return new ApiResponseDto<PersonDetailDto>
                {
                    Success = false,
                    Message = "An error occurred while creating the person",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ApiResponseDto<PersonDetailDto>> UpdatePersonAsync(int personId, UpdatePersonDto updateDto)
        {
            try
            {
                _logger.LogInformation("Updating person: {PersonId}", personId);

                var person = await _unitOfWork.Persons.GetByIdAsync(personId);
                if (person == null || person.IsDeleted)
                {
                    _logger.LogWarning("Person not found or deleted: {PersonId}", personId);
                    return new ApiResponseDto<PersonDetailDto>
                    {
                        Success = false,
                        Message = "Person not found",
                        Errors = new List<string> { $"Person with ID {personId} does not exist" }
                    };
                }

                // Cập nhật thông tin
                person.Name = updateDto.Name;
                person.Bio = updateDto.Bio;
                person.PhotoUrl = updateDto.PhotoUrl;
                person.DateOfBirth = updateDto.DateOfBirth;
                person.Nationality = updateDto.Nationality;
                person.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Persons.Update(person);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Person updated successfully: {PersonId} - {Name}", person.PersonId, person.Name);

                // Lấy thông tin chi tiết với movies
                var personDetail = await _unitOfWork.Persons.GetPersonDetailAsync(personId);
                
                var personDetailDto = MapToPersonDetailDto(personDetail!);

                return new ApiResponseDto<PersonDetailDto>
                {
                    Success = true,
                    Message = "Person updated successfully",
                    Data = personDetailDto
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating person: {PersonId}", personId);
                return new ApiResponseDto<PersonDetailDto>
                {
                    Success = false,
                    Message = "An error occurred while updating the person",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ApiResponseDto<bool>> DeletePersonAsync(int personId)
        {
            try
            {
                _logger.LogInformation("Deleting person: {PersonId}", personId);

                var person = await _unitOfWork.Persons.GetByIdAsync(personId);
                if (person == null || person.IsDeleted)
                {
                    _logger.LogWarning("Person not found or already deleted: {PersonId}", personId);
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Person not found",
                        Errors = new List<string> { $"Person with ID {personId} does not exist" }
                    };
                }

                // Soft delete
                person.IsDeleted = true;
                person.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Persons.Update(person);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Person deleted successfully: {PersonId}", personId);

                return new ApiResponseDto<bool>
                {
                    Success = true,
                    Message = "Person deleted successfully",
                    Data = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting person: {PersonId}", personId);
                return new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "An error occurred while deleting the person",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ApiResponseDto<PersonDetailDto>> RestorePersonAsync(int personId)
        {
            try
            {
                _logger.LogInformation("Restoring person: {PersonId}", personId);

                var person = await _unitOfWork.Persons.GetPersonIncludingDeletedAsync(personId);

                if (person == null)
                {
                    _logger.LogWarning("Person not found: {PersonId}", personId);
                    return new ApiResponseDto<PersonDetailDto>
                    {
                        Success = false,
                        Message = "Person not found",
                        Errors = new List<string> { $"Person with ID {personId} does not exist" }
                    };
                }

                if (!person.IsDeleted)
                {
                    return new ApiResponseDto<PersonDetailDto>
                    {
                        Success = false,
                        Message = "Person is not deleted",
                        Errors = new List<string> { "This person is not in deleted state" }
                    };
                }

                person.IsDeleted = false;
                person.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Persons.Update(person);
                await _unitOfWork.SaveChangesAsync();

                var personDetail = await _unitOfWork.Persons.GetPersonDetailAsync(personId);
                var personDetailDto = MapToPersonDetailDto(personDetail!);

                return new ApiResponseDto<PersonDetailDto>
                {
                    Success = true,
                    Message = "Person restored successfully",
                    Data = personDetailDto
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restoring person: {PersonId}", personId);
                return new ApiResponseDto<PersonDetailDto>
                {
                    Success = false,
                    Message = "An error occurred while restoring the person",
                    Errors = new List<string> { ex.Message }
                };
            }
        }


        private PersonDetailDto MapToPersonDetailDto(Person person)
        {
            return new PersonDetailDto
            {
                PersonId = person.PersonId,
                Name = person.Name,
                Bio = person.Bio,
                PhotoUrl = person.PhotoUrl,
                DateOfBirth = person.DateOfBirth,
                Nationality = person.Nationality,
                Movies = person.MoviePersons?.Select(mp => new PersonMovieDto
                {
                    MovieId = mp.Movie.MovieId,
                    Title = mp.Movie.Title,
                    PosterUrl = mp.Movie.PosterUrl,
                    ReleaseDate = mp.Movie.ReleaseDate,
                    Role = mp.Role,
                    CharacterName = mp.CharacterName
                }).ToList() ?? new List<PersonMovieDto>()
            };
        }

        // TODO: Implement other methods from IPersonService
        public async Task<ApiResponseDto<PaginatedResultDto<PersonDto>>> GetPersonsAsync(PersonFilterDto filter)
        {
            try
            {
                _logger.LogInformation("Getting persons with filter - Search: {Search}, Nationality: {Nationality}, Role: {Role}",
                    filter.Search, filter.Nationality, filter.Role);

                var (persons, totalCount) = await _unitOfWork.Persons.GetPersonsAsync(
                    filter.Search,
                    filter.Nationality,
                    filter.Role,
                    filter.PageNumber,
                    filter.PageSize
                );

                var personDtos = persons.Select(p => new PersonDto
                {
                    PersonId = p.PersonId,
                    Name = p.Name,
                    PhotoUrl = p.PhotoUrl,
                    DateOfBirth = p.DateOfBirth,
                    Nationality = p.Nationality
                }).ToList();

                var paginatedResult = new PaginatedResultDto<PersonDto>
                {
                    Items = personDtos,
                    TotalCount = totalCount,
                    PageNumber = filter.PageNumber,
                    PageSize = filter.PageSize
                };

                _logger.LogInformation("Retrieved {Count} persons out of {Total}", personDtos.Count, totalCount);

                return new ApiResponseDto<PaginatedResultDto<PersonDto>>
                {
                    Success = true,
                    Message = "Persons retrieved successfully",
                    Data = paginatedResult
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting persons with filter");
                return new ApiResponseDto<PaginatedResultDto<PersonDto>>
                {
                    Success = false,
                    Message = "An error occurred while retrieving persons",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ApiResponseDto<PersonDetailDto>> GetPersonByIdAsync(int personId)
        {
            try
            {
                _logger.LogInformation("Getting person detail: {PersonId}", personId);

                var person = await _unitOfWork.Persons.GetPersonDetailAsync(personId);

                if (person == null || person.IsDeleted)
                {
                    _logger.LogWarning("Person not found: {PersonId}", personId);
                    return new ApiResponseDto<PersonDetailDto>
                    {
                        Success = false,
                        Message = "Person not found",
                        Errors = new List<string> { $"Person with ID {personId} does not exist" }
                    };
                }

                var personDetailDto = MapToPersonDetailDto(person);

                _logger.LogInformation("Person detail retrieved successfully: {PersonId} - {Name}", person.PersonId, person.Name);

                return new ApiResponseDto<PersonDetailDto>
                {
                    Success = true,
                    Message = "Person retrieved successfully",
                    Data = personDetailDto
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting person detail: {PersonId}", personId);
                return new ApiResponseDto<PersonDetailDto>
                {
                    Success = false,
                    Message = "An error occurred while retrieving person details",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ApiResponseDto<PaginatedResultDto<PersonMovieDto>>> GetMoviesByPersonAsync(
            int personId,
            int pageNumber,
            int pageSize)
        {
            try
            {
                _logger.LogInformation("Getting movies for person: {PersonId}", personId);

                var person = await _unitOfWork.Persons.GetPersonDetailAsync(personId);

                if (person == null || person.IsDeleted)
                {
                    _logger.LogWarning("Person not found: {PersonId}", personId);
                    return new ApiResponseDto<PaginatedResultDto<PersonMovieDto>>
                    {
                        Success = false,
                        Message = "Person not found",
                        Errors = new List<string> { $"Person with ID {personId} does not exist" }
                    };
                }

                // Lấy danh sách phim từ MoviePersons
                var allMovies = person.MoviePersons
                    .Where(mp => !mp.Movie.IsDeleted) // Chỉ lấy phim chưa xóa
                    .OrderByDescending(mp => mp.Movie.ReleaseDate)
                    .Select(mp => new PersonMovieDto
                    {
                        MovieId = mp.Movie.MovieId,
                        Title = mp.Movie.Title,
                        PosterUrl = mp.Movie.PosterUrl,
                        ReleaseDate = mp.Movie.ReleaseDate,
                        Role = mp.Role,
                        CharacterName = mp.CharacterName
                    })
                    .ToList();

                var totalCount = allMovies.Count;

                // Phân trang
                var paginatedMovies = allMovies
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                var paginatedResult = new PaginatedResultDto<PersonMovieDto>
                {
                    Items = paginatedMovies,
                    TotalCount = totalCount,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                };

                _logger.LogInformation("Retrieved {Count} movies for person {PersonId}", paginatedMovies.Count, personId);

                return new ApiResponseDto<PaginatedResultDto<PersonMovieDto>>
                {
                    Success = true,
                    Message = "Movies retrieved successfully",
                    Data = paginatedResult
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting movies for person: {PersonId}", personId);
                return new ApiResponseDto<PaginatedResultDto<PersonMovieDto>>
                {
                    Success = false,
                    Message = "An error occurred while retrieving movies",
                    Errors = new List<string> { ex.Message }
                };
            }
        }
    }
}