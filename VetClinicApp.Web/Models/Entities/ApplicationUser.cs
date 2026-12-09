using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace VetClinicApp.Web.Models.Entities;

public class ApplicationUser : IdentityUser
{
    [Required]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    // Hayvan sahibinin evcil hayvanları
    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
}