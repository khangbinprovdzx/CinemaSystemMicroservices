using Microsoft.AspNetCore.Mvc;
using MovieService.DTOs.Common;
using MovieService.DTOs.Person;
using MovieService.Services.Interfaces;
using System.Security.Claims;

namespace MovieService.Controllers
{
    [ApiController]
    [Route("api")]
    public class PersonController : ControllerBase
    {
        private readonly IPersonService _personService;
        private readonly ILogger<PersonController> _logger;

        public PersonController(
            IPersonService personService,
            ILogger<PersonController> logger)
        {
            _personService = personService;
            _logger = logger;
        }

        /// <summary>
        /// Tạo người mới - diễn viên/đạo diễn (Admin only)
        /// </summary>
        [HttpPost("admin/persons")]
        public async Task<ActionResult<ApiResponseDto<PersonDetailDto>>> CreatePerson([FromBody] CreatePersonDto createDto)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to create person");
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<PersonDetailDto>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can create persons" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} creating person: {Name}", userId, createDto.Name);

            var result = await _personService.CreatePersonAsync(createDto);

            if (!result.Success)
            {
                _logger.LogWarning("Person creation failed: {Message}", result.Message);
                return BadRequest(result);
            }

            return CreatedAtAction(
                nameof(GetPersonById),
                new { personId = result.Data!.PersonId },
                result);
        }

        /// <summary>
        /// Cập nhật thông tin người (Admin only)
        /// </summary>
        [HttpPut("admin/persons/{personId}")]
        public async Task<ActionResult<ApiResponseDto<PersonDetailDto>>> UpdatePerson(
            int personId,
            [FromBody] UpdatePersonDto updateDto)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to update person {PersonId}", personId);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<PersonDetailDto>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can update persons" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} updating person: {PersonId}", userId, personId);

            var result = await _personService.UpdatePersonAsync(personId, updateDto);

            if (!result.Success)
            {
                _logger.LogWarning("Person update failed: {Message}", result.Message);
                return NotFound(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// Xóa người - soft delete (Admin only)
        /// </summary>
        [HttpDelete("admin/persons/{personId}")]
        public async Task<ActionResult<ApiResponseDto<bool>>> DeletePerson(int personId)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to delete person {PersonId}", personId);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can delete persons" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} deleting person: {PersonId}", userId, personId);

            var result = await _personService.DeletePersonAsync(personId);

            if (!result.Success)
            {
                _logger.LogWarning("Person deletion failed: {Message}", result.Message);
                return NotFound(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// Khôi phục người đã xóa (Admin only)
        /// </summary>
        [HttpPost("admin/persons/{personId}/restore")]
        public async Task<ActionResult<ApiResponseDto<PersonDetailDto>>> RestorePerson(int personId)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to restore person {PersonId}", personId);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<PersonDetailDto>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can restore persons" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} restoring person: {PersonId}", userId, personId);

            var result = await _personService.RestorePersonAsync(personId);

            if (!result.Success)
            {
                _logger.LogWarning("Person restoration failed: {Message}", result.Message);
                return BadRequest(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// Lấy danh sách người với filter (Public)
        /// </summary>
        [HttpGet("persons")]
        public async Task<ActionResult<ApiResponseDto<PaginatedResultDto<PersonDto>>>> GetPersons(
            [FromQuery] PersonFilterDto filter)
        {
            var result = await _personService.GetPersonsAsync(filter);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// Lấy chi tiết người theo ID (Public)
        /// </summary>
        [HttpGet("persons/{personId}")]
        public async Task<ActionResult<ApiResponseDto<PersonDetailDto>>> GetPersonById(int personId)
        {
            var result = await _personService.GetPersonByIdAsync(personId);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// Lấy danh sách phim của người (Public)
        /// </summary>
        [HttpGet("persons/{personId}/movies")]
        public async Task<ActionResult<ApiResponseDto<PaginatedResultDto<PersonMovieDto>>>> GetMoviesByPerson(
            int personId,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            var result = await _personService.GetMoviesByPersonAsync(personId, pageNumber, pageSize);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }
    }
}