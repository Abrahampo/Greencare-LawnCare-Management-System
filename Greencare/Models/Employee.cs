using System.ComponentModel.DataAnnotations;

namespace Greencare.Models;

public class Employee
{
    public int EmployeeID { get; set; }

    [Required]
    public string FirstName { get; set; } = "";

    [Required]
    public string LastName { get; set; } = "";

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Address { get; set; }

    public string? EmploymentType { get; set; }

    public int HoursWorked { get; set; }

    public string? Position { get; set; }
}