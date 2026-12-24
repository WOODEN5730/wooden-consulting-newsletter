using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WoodenNewsletter.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveryRetryTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastAttemptUtc",
                table: "DeliveryRecords",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxRetries",
                table: "DeliveryRecords",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "NextRetryUtc",
                table: "DeliveryRecords",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RetryCount",
                table: "DeliveryRecords",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastAttemptUtc",
                table: "DeliveryRecords");

            migrationBuilder.DropColumn(
                name: "MaxRetries",
                table: "DeliveryRecords");

            migrationBuilder.DropColumn(
                name: "NextRetryUtc",
                table: "DeliveryRecords");

            migrationBuilder.DropColumn(
                name: "RetryCount",
                table: "DeliveryRecords");
        }
    }
}
