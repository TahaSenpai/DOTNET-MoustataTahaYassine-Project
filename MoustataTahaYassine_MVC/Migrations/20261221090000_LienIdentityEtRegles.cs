using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoustataTahaYassine_MVC.Migrations
{
    /// <inheritdoc />
    // Deuxième migration : lien profils <-> comptes Identity, règles de suppression,
    // statut en enum et inscription unique par étudiant et par formation.
    public partial class LienIdentityEtRegles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Formations_Formateurs_FormateurId",
                table: "Formations");

            migrationBuilder.DropForeignKey(
                name: "FK_Inscriptions_Formations_FormationId",
                table: "Inscriptions");

            migrationBuilder.DropIndex(
                name: "IX_Inscriptions_EtudiantId",
                table: "Inscriptions");

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "Formateurs",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "Etudiants",
                type: "nvarchar(450)",
                nullable: true);

            // Anciennes valeurs texte -> noms de l'enum StatutInscription
            migrationBuilder.Sql("UPDATE Inscriptions SET Statut = 'EnAttente' WHERE Statut = N'En attente'");

            migrationBuilder.CreateIndex(
                name: "IX_Inscriptions_EtudiantId_FormationId",
                table: "Inscriptions",
                columns: new[] { "EtudiantId", "FormationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Formateurs_UserId",
                table: "Formateurs",
                column: "UserId",
                unique: true,
                filter: "[UserId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Etudiants_UserId",
                table: "Etudiants",
                column: "UserId",
                unique: true,
                filter: "[UserId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Etudiants_AspNetUsers_UserId",
                table: "Etudiants",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Formateurs_AspNetUsers_UserId",
                table: "Formateurs",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Formations_Formateurs_FormateurId",
                table: "Formations",
                column: "FormateurId",
                principalTable: "Formateurs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Inscriptions_Formations_FormationId",
                table: "Inscriptions",
                column: "FormationId",
                principalTable: "Formations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Etudiants_AspNetUsers_UserId",
                table: "Etudiants");

            migrationBuilder.DropForeignKey(
                name: "FK_Formateurs_AspNetUsers_UserId",
                table: "Formateurs");

            migrationBuilder.DropForeignKey(
                name: "FK_Formations_Formateurs_FormateurId",
                table: "Formations");

            migrationBuilder.DropForeignKey(
                name: "FK_Inscriptions_Formations_FormationId",
                table: "Inscriptions");

            migrationBuilder.DropIndex(
                name: "IX_Inscriptions_EtudiantId_FormationId",
                table: "Inscriptions");

            migrationBuilder.DropIndex(
                name: "IX_Formateurs_UserId",
                table: "Formateurs");

            migrationBuilder.DropIndex(
                name: "IX_Etudiants_UserId",
                table: "Etudiants");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "Formateurs");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "Etudiants");

            migrationBuilder.Sql("UPDATE Inscriptions SET Statut = N'En attente' WHERE Statut = 'EnAttente'");

            migrationBuilder.CreateIndex(
                name: "IX_Inscriptions_EtudiantId",
                table: "Inscriptions",
                column: "EtudiantId");

            migrationBuilder.AddForeignKey(
                name: "FK_Formations_Formateurs_FormateurId",
                table: "Formations",
                column: "FormateurId",
                principalTable: "Formateurs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Inscriptions_Formations_FormationId",
                table: "Inscriptions",
                column: "FormationId",
                principalTable: "Formations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
