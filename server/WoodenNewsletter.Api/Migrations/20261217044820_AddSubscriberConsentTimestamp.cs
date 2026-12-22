using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WoodenNewsletter.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddSubscriberConsentTimestamp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ConsentedUtc",
                table: "Subscribers",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConsentedUtc",
                table: "Subscribers");
        }
    }
}
