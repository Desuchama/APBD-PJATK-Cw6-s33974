using System.ComponentModel.DataAnnotations;

namespace APBD_PJATK_Cw6_s33974.DTOs;

public class UpdateAppointmentRequestDto
{
	[Required]
	public int idPatient { get; set; }
	[Required]
	public int idDoctor { get; set; }
	public DateTime appointmentDate { get; set; }
	[Required]
	public string status { get; set; } = string.Empty;
	[Required]
	public string reason { get; set; } = string.Empty;
	public string? internalNotes { get; set; }
}