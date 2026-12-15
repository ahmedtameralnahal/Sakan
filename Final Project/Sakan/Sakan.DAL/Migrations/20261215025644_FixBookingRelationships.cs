using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sakan.DAL.Migrations
{
    /// <inheritdoc />
    public partial class FixBookingRelationships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Conversations_Bookings_BookingId1",
                table: "Conversations");

            migrationBuilder.DropForeignKey(
                name: "FK_Disputes_Bookings_BookingId1",
                table: "Disputes");

            migrationBuilder.DropForeignKey(
                name: "FK_FinancialTransactions_Bookings_BookingId1",
                table: "FinancialTransactions");

            migrationBuilder.DropForeignKey(
                name: "FK_HostPayouts_Bookings_BookingId1",
                table: "HostPayouts");

            migrationBuilder.DropForeignKey(
                name: "FK_ListingReviews_Bookings_BookingId1",
                table: "ListingReviews");

            migrationBuilder.DropForeignKey(
                name: "FK_PaymentAuthorizations_Bookings_BookingId1",
                table: "PaymentAuthorizations");

            migrationBuilder.DropForeignKey(
                name: "FK_SecurityDeposits_Bookings_BookingId1",
                table: "SecurityDeposits");

            migrationBuilder.DropForeignKey(
                name: "FK_UserReviews_Bookings_BookingId1",
                table: "UserReviews");

            migrationBuilder.DropIndex(
                name: "IX_UserReviews_BookingId1",
                table: "UserReviews");

            migrationBuilder.DropIndex(
                name: "IX_SecurityDeposits_BookingId1",
                table: "SecurityDeposits");

            migrationBuilder.DropIndex(
                name: "IX_PaymentAuthorizations_BookingId1",
                table: "PaymentAuthorizations");

            migrationBuilder.DropIndex(
                name: "IX_ListingReviews_BookingId1",
                table: "ListingReviews");

            migrationBuilder.DropIndex(
                name: "IX_HostPayouts_BookingId1",
                table: "HostPayouts");

            migrationBuilder.DropIndex(
                name: "IX_FinancialTransactions_BookingId1",
                table: "FinancialTransactions");

            migrationBuilder.DropIndex(
                name: "IX_Disputes_BookingId1",
                table: "Disputes");

            migrationBuilder.DropIndex(
                name: "IX_Conversations_BookingId1",
                table: "Conversations");

            migrationBuilder.DropColumn(
                name: "BookingId1",
                table: "UserReviews");

            migrationBuilder.DropColumn(
                name: "BookingId1",
                table: "SecurityDeposits");

            migrationBuilder.DropColumn(
                name: "BookingId1",
                table: "PaymentAuthorizations");

            migrationBuilder.DropColumn(
                name: "BookingId1",
                table: "ListingReviews");

            migrationBuilder.DropColumn(
                name: "BookingId1",
                table: "HostPayouts");

            migrationBuilder.DropColumn(
                name: "BookingId1",
                table: "FinancialTransactions");

            migrationBuilder.DropColumn(
                name: "BookingId1",
                table: "Disputes");

            migrationBuilder.DropColumn(
                name: "BookingId1",
                table: "Conversations");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BookingId1",
                table: "UserReviews",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BookingId1",
                table: "SecurityDeposits",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BookingId1",
                table: "PaymentAuthorizations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BookingId1",
                table: "ListingReviews",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BookingId1",
                table: "HostPayouts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BookingId1",
                table: "FinancialTransactions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BookingId1",
                table: "Disputes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BookingId1",
                table: "Conversations",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserReviews_BookingId1",
                table: "UserReviews",
                column: "BookingId1");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityDeposits_BookingId1",
                table: "SecurityDeposits",
                column: "BookingId1",
                unique: true,
                filter: "[BookingId1] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAuthorizations_BookingId1",
                table: "PaymentAuthorizations",
                column: "BookingId1",
                unique: true,
                filter: "[BookingId1] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ListingReviews_BookingId1",
                table: "ListingReviews",
                column: "BookingId1",
                unique: true,
                filter: "[BookingId1] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_HostPayouts_BookingId1",
                table: "HostPayouts",
                column: "BookingId1");

            migrationBuilder.CreateIndex(
                name: "IX_FinancialTransactions_BookingId1",
                table: "FinancialTransactions",
                column: "BookingId1");

            migrationBuilder.CreateIndex(
                name: "IX_Disputes_BookingId1",
                table: "Disputes",
                column: "BookingId1");

            migrationBuilder.CreateIndex(
                name: "IX_Conversations_BookingId1",
                table: "Conversations",
                column: "BookingId1",
                unique: true,
                filter: "[BookingId1] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Conversations_Bookings_BookingId1",
                table: "Conversations",
                column: "BookingId1",
                principalTable: "Bookings",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Disputes_Bookings_BookingId1",
                table: "Disputes",
                column: "BookingId1",
                principalTable: "Bookings",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_FinancialTransactions_Bookings_BookingId1",
                table: "FinancialTransactions",
                column: "BookingId1",
                principalTable: "Bookings",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_HostPayouts_Bookings_BookingId1",
                table: "HostPayouts",
                column: "BookingId1",
                principalTable: "Bookings",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ListingReviews_Bookings_BookingId1",
                table: "ListingReviews",
                column: "BookingId1",
                principalTable: "Bookings",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_PaymentAuthorizations_Bookings_BookingId1",
                table: "PaymentAuthorizations",
                column: "BookingId1",
                principalTable: "Bookings",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_SecurityDeposits_Bookings_BookingId1",
                table: "SecurityDeposits",
                column: "BookingId1",
                principalTable: "Bookings",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_UserReviews_Bookings_BookingId1",
                table: "UserReviews",
                column: "BookingId1",
                principalTable: "Bookings",
                principalColumn: "Id");
        }
    }
}
