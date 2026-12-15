using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Enums.Finance;

namespace Sakan.DAL.DataBase.Configurations
{
    internal class BookingInstallmentConfiguration : IEntityTypeConfiguration<BookingInstallment>
    {
        public void Configure(EntityTypeBuilder<BookingInstallment> builder)
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Amount).HasPrecision(18, 2);
            builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            builder.ToTable(t =>
            {
                t.HasCheckConstraint("CK_BookingInstallment_Amount", "[Amount] > 0");
                t.HasCheckConstraint("CK_BookingInstallment_Number", "[Number] > 0");
                t.HasCheckConstraint("CK_BookingInstallment_Status", EnumCheck.In<BookingInstallmentStatus>("Status"));
            });

            builder.HasIndex(x => new { x.BookingId, x.Number }).IsUnique();
            builder.HasIndex(x => new { x.Status, x.DueAt });
            builder.HasOne(x => x.Booking).WithMany(b => b.Installments)
                .HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.HostPayout).WithMany()
                .HasForeignKey(x => x.HostPayoutId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
