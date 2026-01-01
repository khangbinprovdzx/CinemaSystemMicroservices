using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TheaterService.Models
{
    /// <summary>
    /// Loại ghế (Normal, VIP, Couple...)
    /// </summary>
    public class SeatType
    {
        [Key]
        public int SeatTypeId { get; set; }

        [Required, MaxLength(50)]
        public string TypeName { get; set; } = string.Empty;

        [MaxLength(255)]
        public string? Description { get; set; }

        /// <summary>
        /// Giá phụ thu so với ghế thường
        /// VD: Ghế VIP +20,000đ, Ghế Couple +50,000đ
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal ExtraPrice { get; set; } = 0;

        /// <summary>
        /// Mã màu để render UI (VD: "#FFD700" cho VIP)
        /// </summary>
        [MaxLength(7)]
        public string? ColorCode { get; set; }

        /// <summary>
        /// Icon để hiển thị (optional)
        /// </summary>
        [MaxLength(50)]
        public string? Icon { get; set; }

        // Navigation Properties
        public ICollection<SeatTemplate>? SeatTemplates { get; set; }
    }
}