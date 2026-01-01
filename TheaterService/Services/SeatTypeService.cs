using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using TheaterService.DTOs.SeatType;
using TheaterService.Models;
using TheaterService.Repositories.Interface;
using TheaterService.Services.Interface;

namespace TheaterService.Services
{
    public class SeatTypeService : ISeatTypeService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<SeatTypeService> _logger;

        public SeatTypeService(IUnitOfWork unitOfWork, ILogger<SeatTypeService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        // ===== PUBLIC APIs =====

        public async Task<List<SeatTypeDto>> GetAllSeatTypesAsync()
        {
            try
            {
                _logger.LogInformation("Getting all seat types");
                var seatTypes = await _unitOfWork.SeatTypes.GetAllAsync();

                return seatTypes.Select(st => new SeatTypeDto
                {
                    SeatTypeId = st.SeatTypeId,
                    TypeName = st.TypeName,
                    Description = st.Description,
                    ExtraPrice = st.ExtraPrice,
                    ColorCode = st.ColorCode,
                    Icon = st.Icon
                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all seat types");
                throw;
            }
        }

        public async Task<SeatTypeDto?> GetSeatTypeByIdAsync(int seatTypeId)
        {
            try
            {
                _logger.LogInformation("Getting seat type with ID: {SeatTypeId}", seatTypeId);
                var seatType = await _unitOfWork.SeatTypes.GetByIdAsync(seatTypeId);

                if (seatType == null)
                {
                    _logger.LogWarning("Seat type with ID {SeatTypeId} not found", seatTypeId);
                    return null;
                }

                return new SeatTypeDto
                {
                    SeatTypeId = seatType.SeatTypeId,
                    TypeName = seatType.TypeName,
                    Description = seatType.Description,
                    ExtraPrice = seatType.ExtraPrice,
                    ColorCode = seatType.ColorCode,
                    Icon = seatType.Icon
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting seat type with ID: {SeatTypeId}", seatTypeId);
                throw;
            }
        }

        public async Task<SeatTypeDto?> GetSeatTypeByNameAsync(string typeName)
        {
            try
            {
                _logger.LogInformation("Getting seat type with name: {TypeName}", typeName);
                var seatType = await _unitOfWork.SeatTypes.GetByNameAsync(typeName);

                if (seatType == null)
                {
                    _logger.LogWarning("Seat type with name {TypeName} not found", typeName);
                    return null;
                }

                return new SeatTypeDto
                {
                    SeatTypeId = seatType.SeatTypeId,
                    TypeName = seatType.TypeName,
                    Description = seatType.Description,
                    ExtraPrice = seatType.ExtraPrice,
                    ColorCode = seatType.ColorCode,
                    Icon = seatType.Icon
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting seat type with name: {TypeName}", typeName);
                throw;
            }
        }

        // ===== ADMIN APIs =====

        public async Task<SeatTypeDto?> CreateSeatTypeAsync(CreateSeatTypeDto dto)
        {
            try
            {
                _logger.LogInformation("Creating new seat type: {TypeName}", dto.TypeName);

                // Kiểm tra trùng tên
                var exists = await _unitOfWork.SeatTypes.ExistsByNameAsync(dto.TypeName);
                if (exists)
                {
                    _logger.LogWarning("Seat type with name {TypeName} already exists", dto.TypeName);
                    throw new InvalidOperationException($"Loại ghế '{dto.TypeName}' đã tồn tại");
                }

                var seatType = new SeatType
                {
                    TypeName = dto.TypeName,
                    Description = dto.Description,
                    ExtraPrice = dto.ExtraPrice,
                    ColorCode = dto.ColorCode,
                    Icon = dto.Icon
                };

                var created = await _unitOfWork.SeatTypes.CreateAsync(seatType);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Seat type created successfully with ID: {SeatTypeId}", created.SeatTypeId);

                return new SeatTypeDto
                {
                    SeatTypeId = created.SeatTypeId,
                    TypeName = created.TypeName,
                    Description = created.Description,
                    ExtraPrice = created.ExtraPrice,
                    ColorCode = created.ColorCode,
                    Icon = created.Icon
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating seat type: {TypeName}", dto.TypeName);
                throw;
            }
        }

        public async Task<SeatTypeDto?> UpdateSeatTypeAsync(int seatTypeId, UpdateSeatTypeDto dto)
        {
            try
            {
                _logger.LogInformation("Updating seat type with ID: {SeatTypeId}", seatTypeId);

                var seatType = await _unitOfWork.SeatTypes.GetByIdAsync(seatTypeId);
                if (seatType == null)
                {
                    _logger.LogWarning("Seat type with ID {SeatTypeId} not found", seatTypeId);
                    throw new KeyNotFoundException($"Không tìm thấy loại ghế với ID {seatTypeId}");
                }

                // Cập nhật các trường nếu có giá trị mới
                if (!string.IsNullOrWhiteSpace(dto.TypeName))
                {
                    // Kiểm tra trùng tên (ngoại trừ chính nó)
                    var existingType = await _unitOfWork.SeatTypes.GetByNameAsync(dto.TypeName);
                    if (existingType != null && existingType.SeatTypeId != seatTypeId)
                    {
                        _logger.LogWarning("Seat type with name {TypeName} already exists", dto.TypeName);
                        throw new InvalidOperationException($"Loại ghế '{dto.TypeName}' đã tồn tại");
                    }
                    seatType.TypeName = dto.TypeName;
                }

                if (dto.Description != null)
                    seatType.Description = dto.Description;

                if (dto.ExtraPrice.HasValue)
                    seatType.ExtraPrice = dto.ExtraPrice.Value;

                if (dto.ColorCode != null)
                    seatType.ColorCode = dto.ColorCode;

                if (dto.Icon != null)
                    seatType.Icon = dto.Icon;

                await _unitOfWork.SeatTypes.UpdateAsync(seatType);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Seat type updated successfully: {SeatTypeId}", seatTypeId);

                return new SeatTypeDto
                {
                    SeatTypeId = seatType.SeatTypeId,
                    TypeName = seatType.TypeName,
                    Description = seatType.Description,
                    ExtraPrice = seatType.ExtraPrice,
                    ColorCode = seatType.ColorCode,
                    Icon = seatType.Icon
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating seat type with ID: {SeatTypeId}", seatTypeId);
                throw;
            }
        }

        public async Task<bool> DeleteSeatTypeAsync(int seatTypeId)
        {
            try
            {
                _logger.LogInformation("Deleting seat type with ID: {SeatTypeId}", seatTypeId);

                var seatType = await _unitOfWork.SeatTypes.GetByIdAsync(seatTypeId);
                if (seatType == null)
                {
                    _logger.LogWarning("Seat type with ID {SeatTypeId} not found", seatTypeId);
                    throw new KeyNotFoundException($"Không tìm thấy loại ghế với ID {seatTypeId}");
                }

                // Kiểm tra có ghế nào đang dùng không
                var isUsed = await _unitOfWork.SeatTypes.IsUsedAsync(seatTypeId);
                if (isUsed)
                {
                    var count = await _unitOfWork.SeatTypes.CountSeatsUsingTypeAsync(seatTypeId);
                    _logger.LogWarning("Cannot delete seat type {SeatTypeId}, {Count} seats are using it", seatTypeId, count);
                    throw new InvalidOperationException($"Không thể xóa loại ghế này vì có {count} ghế đang sử dụng");
                }

                var deleted = await _unitOfWork.SeatTypes.DeleteAsync(seatTypeId);
                if (deleted)
                {
                    await _unitOfWork.SaveChangesAsync();
                    _logger.LogInformation("Seat type deleted successfully: {SeatTypeId}", seatTypeId);
                }

                return deleted;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting seat type with ID: {SeatTypeId}", seatTypeId);
                throw;
            }
        }

        public async Task<bool> IsSeatTypeInUseAsync(int seatTypeId)
        {
            try
            {
                return await _unitOfWork.SeatTypes.IsUsedAsync(seatTypeId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if seat type {SeatTypeId} is in use", seatTypeId);
                throw;
            }
        }

        public async Task<int> CountSeatsUsingSeatTypeAsync(int seatTypeId)
        {
            try
            {
                return await _unitOfWork.SeatTypes.CountSeatsUsingTypeAsync(seatTypeId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error counting seats using seat type {SeatTypeId}", seatTypeId);
                throw;
            }
        }
    }
}