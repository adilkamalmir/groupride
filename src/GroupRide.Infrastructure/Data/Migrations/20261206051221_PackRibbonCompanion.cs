using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GroupRide.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class PackRibbonCompanion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "DestinationName",
                table: "Rides",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<double>(
                name: "DestinationLng",
                table: "Rides",
                type: "double precision",
                nullable: true,
                oldClrType: typeof(double),
                oldType: "double precision");

            migrationBuilder.AlterColumn<double>(
                name: "DestinationLat",
                table: "Rides",
                type: "double precision",
                nullable: true,
                oldClrType: typeof(double),
                oldType: "double precision");

            migrationBuilder.AddColumn<int>(
                name: "OffRouteDurationSeconds",
                table: "Rides",
                type: "integer",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.AddColumn<double>(
                name: "OffRouteThresholdMeters",
                table: "Rides",
                type: "double precision",
                nullable: false,
                defaultValue: 150.0);

            migrationBuilder.AddColumn<int>(
                name: "OfflineThresholdSeconds",
                table: "Rides",
                type: "integer",
                nullable: false,
                defaultValue: 60);

            migrationBuilder.AddColumn<int>(
                name: "StaleThresholdSeconds",
                table: "Rides",
                type: "integer",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.AddColumn<double>(
                name: "TotalRouteDistanceKm",
                table: "Rides",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "WarningThresholdMeters",
                table: "Rides",
                type: "double precision",
                nullable: false,
                defaultValue: 250.0);

            migrationBuilder.AddColumn<double>(
                name: "LastAlongRouteMeters",
                table: "RideMembers",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "LastLateralOffRouteMeters",
                table: "RideMembers",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LeftAt",
                table: "RideMembers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "MovingTimeSeconds",
                table: "RideMembers",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<DateTime>(
                name: "PausedAt",
                table: "RideMembers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecipientsJson",
                table: "Alerts",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OffRouteDurationSeconds",
                table: "Rides");

            migrationBuilder.DropColumn(
                name: "OffRouteThresholdMeters",
                table: "Rides");

            migrationBuilder.DropColumn(
                name: "OfflineThresholdSeconds",
                table: "Rides");

            migrationBuilder.DropColumn(
                name: "StaleThresholdSeconds",
                table: "Rides");

            migrationBuilder.DropColumn(
                name: "TotalRouteDistanceKm",
                table: "Rides");

            migrationBuilder.DropColumn(
                name: "WarningThresholdMeters",
                table: "Rides");

            migrationBuilder.DropColumn(
                name: "LastAlongRouteMeters",
                table: "RideMembers");

            migrationBuilder.DropColumn(
                name: "LastLateralOffRouteMeters",
                table: "RideMembers");

            migrationBuilder.DropColumn(
                name: "LeftAt",
                table: "RideMembers");

            migrationBuilder.DropColumn(
                name: "MovingTimeSeconds",
                table: "RideMembers");

            migrationBuilder.DropColumn(
                name: "PausedAt",
                table: "RideMembers");

            migrationBuilder.DropColumn(
                name: "RecipientsJson",
                table: "Alerts");

            migrationBuilder.AlterColumn<string>(
                name: "DestinationName",
                table: "Rides",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<double>(
                name: "DestinationLng",
                table: "Rides",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0,
                oldClrType: typeof(double),
                oldType: "double precision",
                oldNullable: true);

            migrationBuilder.AlterColumn<double>(
                name: "DestinationLat",
                table: "Rides",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0,
                oldClrType: typeof(double),
                oldType: "double precision",
                oldNullable: true);
        }
    }
}
