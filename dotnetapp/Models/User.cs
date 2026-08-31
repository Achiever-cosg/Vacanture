using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace dotnetapp.Models
{
    public class User
    {
        [Key]
        public long? UserId { get; set; }
        public string? Email { get; set; }
        public string? Password { get; set; }
        public string? UserName { get; set; }
        public string? MobileNumber { get; set; }
        
        [Column(TypeName = "nvarchar(32)")]
        public UserRole UserRole { get; set; }
    }
}

