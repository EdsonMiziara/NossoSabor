using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NossoSabor.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RestaurantVisitTypeAddedByAndJointReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AddedById",
                table: "Restaurants",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "JointReview",
                table: "Restaurants",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VisitType",
                table: "Restaurants",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Restaurants_AddedById",
                table: "Restaurants",
                column: "AddedById");

            migrationBuilder.AddForeignKey(
                name: "FK_Restaurants_Users_AddedById",
                table: "Restaurants",
                column: "AddedById",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Restaurants_Users_AddedById",
                table: "Restaurants");

            migrationBuilder.DropIndex(
                name: "IX_Restaurants_AddedById",
                table: "Restaurants");

            migrationBuilder.DropColumn(
                name: "AddedById",
                table: "Restaurants");

            migrationBuilder.DropColumn(
                name: "JointReview",
                table: "Restaurants");

            migrationBuilder.DropColumn(
                name: "VisitType",
                table: "Restaurants");
        }
    }
}
