using LensFlow.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LensFlow.Infrastructure.Persistence.Configurations;

public sealed class PatientConfiguration
    : IEntityTypeConfiguration<Patient>
{
    public void Configure(
        EntityTypeBuilder<Patient> builder)
    {
        builder.ToTable(
            "Patients",
            "sales");

        builder.HasKey(patient => patient.Id);

        builder.Property(patient => patient.FirstName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(patient => patient.LastName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(patient => patient.SecondLastName)
            .HasMaxLength(100);

        builder.Property(patient => patient.Phone)
            .HasMaxLength(30);

        builder.Property(patient => patient.Email)
            .HasMaxLength(150);

        builder.Property(patient => patient.Notes)
            .HasMaxLength(1000);

        builder.Property(patient => patient.CreatedAtUtc)
            .IsRequired();

        builder.HasOne(patient =>
                patient.OpticalCustomer)
            .WithMany(customer =>
                customer.Patients)
            .HasForeignKey(patient =>
                patient.OpticalCustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(patient =>
            patient.OpticalCustomerId);

        builder.HasIndex(patient =>
            patient.LastName);

        builder.HasIndex(patient =>
            patient.FirstName);
    }
}