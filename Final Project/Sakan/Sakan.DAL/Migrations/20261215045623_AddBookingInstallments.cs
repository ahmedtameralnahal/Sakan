using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sakan.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingInstallments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_HostPayouts_BookingId_PayoutType",
                table: "HostPayouts");

            migrationBuilder.DropCheckConstraint(
                name: "CK_HostPayout_Type",
                table: "HostPayouts");

            migrationBuilder.CreateTable(
                name: "BookingInstallments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BookingId = table.Column<int>(type: "int", nullable: false),
                    Number = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DueAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    GraceEndsAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PaidAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    HostPayoutId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingInstallments", x => x.Id);
                    table.CheckConstraint("CK_BookingInstallment_Amount", "[Amount] > 0");
                    table.CheckConstraint("CK_BookingInstallment_Number", "[Number] > 0");
                    table.CheckConstraint("CK_BookingInstallment_Status", "[Status] IN ('Pending','Paid','PastDue','Cancelled')");
                    table.ForeignKey(
                        name: "FK_BookingInstallments_Bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "Bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BookingInstallments_HostPayouts_HostPayoutId",
                        column: x => x.HostPayoutId,
                        principalTable: "HostPayouts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HostPayouts_BookingId_PayoutType",
                table: "HostPayouts",
                columns: new[] { "BookingId", "PayoutType" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_HostPayout_Type",
                table: "HostPayouts",
                sql: "[PayoutType] IN ('RentalRelease','RentalInstallment','DamageCompensation')");

            migrationBuilder.CreateIndex(
                name: "IX_BookingInstallments_BookingId_Number",
                table: "BookingInstallments",
                columns: new[] { "BookingId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BookingInstallments_HostPayoutId",
                table: "BookingInstallments",
                column: "HostPayoutId");

            migrationBuilder.CreateIndex(
                name: "IX_BookingInstallments_Status_DueAt",
                table: "BookingInstallments",
                columns: new[] { "Status", "DueAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BookingInstallments");

            migrationBuilder.DropIndex(
                name: "IX_HostPayouts_BookingId_PayoutType",
                table: "HostPayouts");

            migrationBuilder.DropCheckConstraint(
                name: "CK_HostPayout_Type",
                table: "HostPayouts");

            migrationBuilder.CreateIndex(
                name: "IX_HostPayouts_BookingId_PayoutType",
                table: "HostPayouts",
                columns: new[] { "BookingId", "PayoutType" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_HostPayout_Type",
                table: "HostPayouts",
                sql: "[PayoutType] IN ('RentalRelease','DamageCompensation')");
        }
    }
}
