using MediPredict.Data.DatabaseContext;
using MediPredict.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace MediPredict.Data
{
    public static class PermissionSeeder
    {
        public static async Task SeedPermissionsAndRolesAsync(ApplicationDbContext context)
        {
            // Check if already seeded
            if (await context.Permissions.AnyAsync())
                return;

            // Define Permissions
            var permissions = new List<Permission>
            {
                // Patient Management
                new Permission { Name = "ViewPatients", Description = "View patient information", Category = "Patients" },
                new Permission { Name = "CreatePatient", Description = "Create new patient records", Category = "Patients" },
                new Permission { Name = "UpdatePatient", Description = "Update patient information", Category = "Patients" },
                new Permission { Name = "DeletePatient", Description = "Delete patient records", Category = "Patients" },
                
                // Doctor Management
                new Permission { Name = "ViewDoctors", Description = "View doctor information", Category = "Doctors" },
                new Permission { Name = "CreateDoctor", Description = "Create new doctor records", Category = "Doctors" },
                new Permission { Name = "UpdateDoctor", Description = "Update doctor information", Category = "Doctors" },
                new Permission { Name = "DeleteDoctor", Description = "Delete doctor records", Category = "Doctors" },
                new Permission { Name = "VerifyDoctor", Description = "Verify doctor credentials", Category = "Doctors" },
                
                // Appointment Management
                new Permission { Name = "ViewAppointments", Description = "View appointments", Category = "Appointments" },
                new Permission { Name = "CreateAppointment", Description = "Create new appointments", Category = "Appointments" },
                new Permission { Name = "UpdateAppointment", Description = "Update appointment details", Category = "Appointments" },
                new Permission { Name = "CancelAppointment", Description = "Cancel appointments", Category = "Appointments" },
                new Permission { Name = "ViewOwnAppointments", Description = "View own appointments only", Category = "Appointments" },
                
                // Symptom & Prediction
                new Permission { Name = "ViewSymptoms", Description = "View symptom data", Category = "Symptoms" },
                new Permission { Name = "CreateSymptomEntry", Description = "Create symptom entries", Category = "Symptoms" },
                new Permission { Name = "ViewPredictions", Description = "View AI predictions", Category = "Predictions" },
                new Permission { Name = "CreatePrediction", Description = "Generate AI predictions", Category = "Predictions" },
                
                // Consultation & Prescription
                new Permission { Name = "ViewConsultations", Description = "View consultation records", Category = "Consultations" },
                new Permission { Name = "CreateConsultation", Description = "Create consultation records", Category = "Consultations" },
                new Permission { Name = "UpdateConsultation", Description = "Update consultation records", Category = "Consultations" },
                new Permission { Name = "ViewPrescriptions", Description = "View prescriptions", Category = "Prescriptions" },
                new Permission { Name = "CreatePrescription", Description = "Create prescriptions", Category = "Prescriptions" },
                new Permission { Name = "UpdatePrescription", Description = "Update prescriptions", Category = "Prescriptions" },
                
                // Organization Management
                new Permission { Name = "ViewOrganizations", Description = "View healthcare organizations", Category = "Organizations" },
                new Permission { Name = "CreateOrganization", Description = "Create healthcare organizations", Category = "Organizations" },
                new Permission { Name = "UpdateOrganization", Description = "Update organization details", Category = "Organizations" },
                new Permission { Name = "DeleteOrganization", Description = "Delete organizations", Category = "Organizations" },
                
                // Affiliation Management
                new Permission { Name = "ViewAffiliations", Description = "View doctor affiliations", Category = "Affiliations" },
                new Permission { Name = "ManageAffiliations", Description = "Manage doctor affiliations", Category = "Affiliations" },
                
                // Notification Management
                new Permission { Name = "ViewNotifications", Description = "View notification logs", Category = "Notifications" },
                new Permission { Name = "ManageNotifications", Description = "Manage and retry notifications", Category = "Notifications" },
                
                // System Administration
                new Permission { Name = "ViewUsers", Description = "View all users", Category = "Admin" },
                new Permission { Name = "ManageUsers", Description = "Create, update, delete users", Category = "Admin" },
                new Permission { Name = "ManageRoles", Description = "Manage roles and permissions", Category = "Admin" },
                new Permission { Name = "ViewSystemLogs", Description = "View system logs", Category = "Admin" },
                new Permission { Name = "ManageSystemSettings", Description = "Manage system settings", Category = "Admin" }
            };

            await context.Permissions.AddRangeAsync(permissions);
            await context.SaveChangesAsync();

            // Define Roles
            var adminRole = new Role { Name = "Admin", Description = "System administrator with full access" };
            var doctorRole = new Role { Name = "Doctor", Description = "Medical doctor with patient consultation access" };
            var patientRole = new Role { Name = "Patient", Description = "Patient with limited access to own records" };

            await context.Roles.AddRangeAsync(new[] { adminRole, doctorRole, patientRole });
            await context.SaveChangesAsync();

            // Assign Permissions to Admin Role (all permissions)
            var adminPermissions = permissions.Select(p => new RolePermission
            {
                RoleId = adminRole.Id,
                PermissionId = p.Id
            }).ToList();

            // Assign Permissions to Doctor Role
            var doctorPermissionNames = new[]
            {
                "ViewPatients", "UpdatePatient",
                "ViewDoctors", "UpdateDoctor",
                "ViewAppointments", "UpdateAppointment", "ViewOwnAppointments",
                "ViewSymptoms", "ViewPredictions",
                "ViewConsultations", "CreateConsultation", "UpdateConsultation",
                "ViewPrescriptions", "CreatePrescription", "UpdatePrescription",
                "ViewAffiliations", "ManageAffiliations",
                "ViewNotifications"
            };

            var doctorPermissions = permissions
                .Where(p => doctorPermissionNames.Contains(p.Name))
                .Select(p => new RolePermission
                {
                    RoleId = doctorRole.Id,
                    PermissionId = p.Id
                }).ToList();

            // Assign Permissions to Patient Role
            var patientPermissionNames = new[]
            {
                "ViewOwnAppointments", "CreateAppointment", "CancelAppointment",
                "ViewSymptoms", "CreateSymptomEntry",
                "ViewPredictions",
                "ViewConsultations", "ViewPrescriptions"
            };

            var patientPermissions = permissions
                .Where(p => patientPermissionNames.Contains(p.Name))
                .Select(p => new RolePermission
                {
                    RoleId = patientRole.Id,
                    PermissionId = p.Id
                }).ToList();

            await context.RolePermissions.AddRangeAsync(adminPermissions);
            await context.RolePermissions.AddRangeAsync(doctorPermissions);
            await context.RolePermissions.AddRangeAsync(patientPermissions);
            await context.SaveChangesAsync();
        }
    }
}
