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
		                      SELECT IdAppointment, AppointmentDate, Status, Reason, p.Email,
		                             p.FirstName + N' ' + p.LastName AS PatientFullName, p.PhoneNumber, LicenseNumber, InternalNotes, CreatedAt
		                      FROM dbo.Appointments
		                      JOIN dbo.Patients p ON dbo.Appointments.IdPatient = p.IdPatient
		                      JOIN dbo.Doctors ON dbo.Appointments.IdDoctor = dbo.Doctors.IdDoctor
		                      WHERE (@appointmentId = IdAppointment)
		                      """;
		command.Parameters.AddWithValue("@appointmentId", id);
		connection.Open();
		var reader = command.ExecuteReader();
		if (reader.Read())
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
					InternalNotes = reader.IsDBNull(8) ? null : reader.GetString(8),
					RecordDate =  reader.GetDateTime(9),
				}
			;
			return Ok(appointment);
		}
		return NotFound();
	}

	[HttpPost]
	public IActionResult Post([FromBody] CreateAppointmentRequestDto cAppReq)
	{
		if (cAppReq.reason.Length > 250) return BadRequest("Reason is too long");
		if (cAppReq.appointmentDate < DateTime.Now) return BadRequest("Appointment Date cannot be in the past");
		var connectionString = configuration.GetConnectionString("DefaultConnection");
		using var connection = new SqlConnection(connectionString);
		using var command = new SqlCommand();
		command.Connection = connection;
		command.CommandText = """
		                      INSERT INTO appointments(IdPatient, IdDoctor, AppointmentDate, Status, Reason)
		                      OUTPUT INSERTED.IdAppointment
		                      SELECT @PatientId, @DoctorId, @Date, @Status, @Reason
		                      WHERE EXISTS (
		                      	SELECT 1 FROM dbo.Doctors d
		                      	JOIN dbo.Patients p ON p.IdPatient = @PatientId
		                      	WHERE d.IdDoctor = @DoctorId 
		                      	AND d.IsActive = 1
		                      	AND p.IsActive = 1
		                      )
		                      AND NOT EXISTS (
		                      	SELECT 1
		                      	FROM dbo.appointments a
		                      	WHERE a.IdDoctor = @DoctorId
		                      	AND a.AppointmentDate = @Date
		                      )
		                      """;
		command.Parameters.AddWithValue("@PatientId", cAppReq.idPatient);
		command.Parameters.AddWithValue("@DoctorId", cAppReq.idDoctor);
		command.Parameters.AddWithValue("@Date", cAppReq.appointmentDate);
		command.Parameters.AddWithValue("@Status", "Scheduled");
		command.Parameters.AddWithValue("@Reason", cAppReq.reason);
		connection.Open();
		var result = command.ExecuteScalar();
		
		if (result == null) return Conflict("Patient or Doctor inactive/busy");
		
		int newId = (int) result;

		return CreatedAtAction(nameof(GetById), new { id = newId }, newId);
	}

	[HttpPut("{id:int}")]
	public IActionResult Put([FromBody] UpdateAppointmentRequestDto uAppReq, int id)
	{
		if (uAppReq.reason.Length > 250) return BadRequest("Reason is too long");
		if (uAppReq.status != "Scheduled" && 
		    uAppReq.status != "Completed" && 
		    uAppReq.status != "Cancelled") return BadRequest("Wrong status code");
		var connectionString = configuration.GetConnectionString("DefaultConnection");
		using var connection = new SqlConnection(connectionString);
		
		var checkCommand = new SqlCommand();
		checkCommand.CommandText = "SELECT 1 FROM appointments WHERE IdAppointment = @Id";
		checkCommand.Connection = connection;
		checkCommand.Parameters.AddWithValue("@Id", id);
		connection.Open();
		
		if (checkCommand.ExecuteScalar() == null) return NotFound();
		
		using var command = new SqlCommand();
		command.Connection = connection;
		command.CommandText = """
		                      UPDATE appointments SET IdPatient = @PatientId, IdDoctor = @DoctorId, 
		                                              AppointmentDate = @Date, Status = @Status, Reason = @Reason
		                      OUTPUT INSERTED.IdAppointment
		                      WHERE IdAppointment = @Id
		                      AND EXISTS (
		                      	SELECT 1 FROM dbo.Doctors d
		                      	JOIN dbo.Patients p ON p.IdPatient = @PatientId
		                      	WHERE d.IdDoctor = @DoctorId 
		                      	AND d.IsActive = 1
		                      	AND p.IsActive = 1 
		                      	)
		                      AND NOT EXISTS (
		                      	SELECT 1 FROM dbo.appointments a
		                      	WHERE a.IdAppointment = @Id
		                      	AND a.Status = 'Completed'
		                      	AND a.AppointmentDate != @Date
		                      )
		                      AND NOT EXISTS (
		                      	SELECT 1 FROM dbo.appointments a
		                      	WHERE a.IdDoctor = @DoctorId
		                      	AND a.AppointmentDate = @Date
		                      	AND a.IdAppointment != @Id
		                      )
		                      """;
		command.Parameters.AddWithValue("@PatientId", uAppReq.idPatient);
		command.Parameters.AddWithValue("@DoctorId", uAppReq.idDoctor);
		command.Parameters.AddWithValue("@Date", uAppReq.appointmentDate);
		command.Parameters.AddWithValue("@Status", uAppReq.status);
		command.Parameters.AddWithValue("@Reason", uAppReq.reason);
		command.Parameters.AddWithValue("@Id", id);
		
		var result = command.ExecuteScalar();
		
		if (result == null) return Conflict("Patient or Doctor inactive/busy");
		
		int modifiedId = (int) result;

		return Ok(modifiedId);
	}

	[HttpDelete("{id:int}")]
	public IActionResult Delete(int id)
	{
		var connectionString = configuration.GetConnectionString("DefaultConnection");
		using var connection = new SqlConnection(connectionString);
		
		var checkCommand = new SqlCommand();
		checkCommand.CommandText = "SELECT 1 FROM appointments WHERE IdAppointment = @Id";
		checkCommand.Connection = connection;
		checkCommand.Parameters.AddWithValue("@Id", id);
		connection.Open();
		
		if (checkCommand.ExecuteScalar() == null) return NotFound();
		using var command = new SqlCommand();
		command.Connection = connection;
		command.CommandText = """
		                      DELETE FROM appointments
		                      WHERE IdAppointment = @Id
		                      AND Status != 'Completed'
		                      """;
		command.Parameters.AddWithValue("@Id", id);
		
		int rows = command.ExecuteNonQuery();
		
		if (rows == 1) return NoContent();
		
		return Conflict("Can't delete completed appointment");
	}
}