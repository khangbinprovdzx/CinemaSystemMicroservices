using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MovieService.Models
{
    public class Person
    {
        public int PersonId { get; set; }
        
        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;
        
        [MaxLength(2000)]
        public string? Bio { get; set; }
        
        [MaxLength(500)]
        public string? PhotoUrl { get; set; }
        
        public DateTime? DateOfBirth { get; set; }
        
        [MaxLength(100)]
        public string? Nationality { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        public bool IsDeleted { get; set; } = false;

        // Navigation
        public ICollection<MoviePerson> MoviePersons { get; set; } = new List<MoviePerson>();
    }
}