using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImageGallery.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddPublicImagesSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPublic",
                table: "ImageFiles",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsPublic",
                table: "ImageFiles");
        }
    }
}
