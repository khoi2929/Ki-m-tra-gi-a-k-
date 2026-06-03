using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace kiemtragk.Models;

public class ApplicationUser : IdentityUser
{
    [Required]
    [StringLength(100)]
    public string FullName { get; set; }

    // Navigation property
    public virtual ICollection<Enrollment> Enrollments { get; set; }
}