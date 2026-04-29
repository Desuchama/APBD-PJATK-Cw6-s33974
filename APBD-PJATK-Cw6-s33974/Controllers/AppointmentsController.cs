using APBD_PJATK_Cw6_s33974.DTOs;
using Microsoft.Data.SqlClient;

namespace APBD_PJATK_Cw6_s33974.Controllers;

using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class AppointmentsController : ControllerBase
{
	private IConfiguration configuration;
	public AppointmentsController(IConfiguration configuration)
	{
		this.configuration = configuration;
	}
	
	[HttpGet]
	public IActionResult Get(string? status, string? patientLastName)
	{
		var connectionString = configuration.GetConnectionString("DefaultConnection");
		using var connection = new SqlConnection(connectionString);
		using var command = new SqlCommand();
		command.Connection = connection;
		command.CommandText = """
		                      SELECT IdAppointment, AppointmentDate, Status, Reason, Email, FirstName + N' ' + LastName AS PatientFullName
		                      FROM dbo.Appointments
		                      JOIN dbo.Patients ON dbo.Appointments.IdPatient = dbo.Patients.IdPatient
		                      WHERE (@status IS NULL OR Status = @status)
		                      AND (@patientLastName IS NULL OR LastName = @patientLastName)
		                      """;
		if (status != null)
			command.Parameters.AddWithValue("@status", status);
		else command.Parameters.AddWithValue("@status", DBNull.Value);

		if (patientLastName != null)
			command.Parameters.AddWithValue("@patientLastName", patientLastName);
		else command.Parameters.AddWithValue("@patientLastName", DBNull.Value);
		
		connection.Open();
		var reader = command.ExecuteReader();
		var appointments = new List<AppointmentListDto>();
		while (reader.Read())
		{
			appointments.Add(
				new AppointmentListDto
				{
					IdAppointment = reader.GetInt32(0),
					AppointmentDate = reader.GetDateTime(1),
					Status = reader.GetString(2),
					Reason = reader.GetString(3),
					PatientFullName = reader.GetString(5),
					PatientEmail = reader.GetString(4),
				}
			);
		}

		return Ok(appointments);
	}

	[HttpGet("{id:int}")]
	public IActionResult GetById(int id)
	{
		var connectionString = configuration.GetConnectionString("DefaultConnection");
		using var connection = new SqlConnection(connectionString);
		using var command = new SqlCommand();
		command.Connection = connection;
		command.CommandText = """
		                      SELECT IdAppointment, AppointmentDate, Status, Reason, Email,
		                             FirstName + N' ' + LastName AS PatientFullName, Phone, LicenseNumber, InternalNotes, CreatedAt
		                      FROM dbo.Appointments
		                      JOIN dbo.Patients ON dbo.Appointments.IdPatient = dbo.Patients.IdPatient
		                      JOIN dbo.Doctors ON dbo.Appointments.IdDoctor = dbo.Doctors.IdDoctor
		                      WHERE (@appointmentId = IdAppointment)
		                      AND (@patientLastName IS NULL OR LastName = @patientLastName)
		                      """;
		command.Parameters.AddWithValue("@appointmentId", id);
		connection.Open();
		var reader = command.ExecuteReader();
		while (reader.Read())
		{
			var appointment =
				new AppointmentDetailsDto
				{
					IdAppointment = reader.GetInt32(0),
					AppointmentDate = reader.GetDateTime(1),
					Status = reader.GetString(2),
					Reason = reader.GetString(3),
					PatientFullName = reader.GetString(5),
					PatientEmail = reader.GetString(4),
					PatientPhone = reader.GetString(6),
					DoctorsLicence =  reader.GetString(7),
					InternalNotes = reader.GetString(8),
					RecordDate =  reader.GetDateTime(9),
				}
			;
		}

		return Ok();
	}
}