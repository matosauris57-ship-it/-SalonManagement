using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Salon.Infrastructure.Persistence;

#nullable disable

namespace Salon.Infrastructure.Migrations;

[DbContext(typeof(SalonDbContext))]
[Migration("20261209170000_AddBlog")]
public class AddBlog : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "BlogCategories",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                Slug = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BlogCategories", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "BlogSettings",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                About = table.Column<string>(type: "nvarchar(800)", maxLength: 800, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BlogSettings", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "BlogPosts",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                CategoryId = table.Column<int>(type: "int", nullable: false),
                Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                Slug = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                Excerpt = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                AuthorName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Tags = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                CoverFileName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                CoverContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                PublishedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BlogPosts", x => x.Id);
                table.ForeignKey(
                    name: "FK_BlogPosts_BlogCategories_CategoryId",
                    column: x => x.CategoryId,
                    principalTable: "BlogCategories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "BlogComments",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                PostId = table.Column<int>(type: "int", nullable: false),
                AuthorName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Body = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BlogComments", x => x.Id);
                table.ForeignKey(
                    name: "FK_BlogComments_BlogPosts_PostId",
                    column: x => x.PostId,
                    principalTable: "BlogPosts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(name: "IX_BlogCategories_Slug", table: "BlogCategories", column: "Slug", unique: true);
        migrationBuilder.CreateIndex(name: "IX_BlogPosts_Slug", table: "BlogPosts", column: "Slug", unique: true);
        migrationBuilder.CreateIndex(name: "IX_BlogPosts_Status", table: "BlogPosts", column: "Status");
        migrationBuilder.CreateIndex(name: "IX_BlogPosts_CategoryId", table: "BlogPosts", column: "CategoryId");
        migrationBuilder.CreateIndex(name: "IX_BlogComments_PostId", table: "BlogComments", column: "PostId");

        migrationBuilder.InsertData(
            table: "BlogCategories",
            columns: new[] { "Id", "Name", "Slug" },
            values: new object[,]
            {
                { 1, "Cuidado del cabello", "cuidado-del-cabello" },
                { 2, "Maquillaje", "maquillaje" },
                { 3, "Cuidado de la piel", "cuidado-de-la-piel" },
                { 4, "Novias", "novias" },
                { 5, "Noticias del salón", "noticias-del-salon" }
            });

        migrationBuilder.InsertData(
            table: "BlogSettings",
            columns: new[] { "Id", "About" },
            values: new object[]
            {
                1,
                "Consejos breves y prácticos del equipo de IVE Beauty sobre cabello, maquillaje y cuidado de la piel. Hay una entrada nueva cada semana."
            });

        migrationBuilder.InsertData(
            table: "BlogPosts",
            columns: new[]
            {
                "Id", "CategoryId", "Title", "Slug", "Excerpt", "Body", "AuthorName", "Tags",
                "Status", "PublishedAt", "CreatedAt"
            },
            values: new object[,]
            {
                {
                    1, 1,
                    "Cinco hábitos para un cabello brillante este invierno",
                    "cinco-habitos-para-un-cabello-brillante",
                    "Las herramientas de calor, las duchas calientes y el aire seco lo resienten. Estos cinco hábitos lo dejan suave, brillante y fuerte hasta la primavera.",
                    "El invierno reseca la fibra. El aire de la calefacción, el agua muy caliente y el secador a tope se notan en las puntas antes que en el espejo.\n\nDeja el champú solo en el cuero y el acondicionador de medios a puntas. Una vez a la semana, una mascarilla de diez minutos basta.\n\nBaja un punto la temperatura del secador y termina con aire frío. El calor alto rompe la cutícula y el brillo se va con ella.\n\nDuerme con el pelo seco y, si lo recoges, que sea flojo. Un coletero fino deja marca y rompe el cabello justo donde se ve.\n\nSi usas plancha, que sea sobre pelo seco y con protector. Tres pasadas bien hechas dejan más brillo que diez deprisa.",
                    "Maya Álvarez", "cabello, cuidado, productos",
                    "Published",
                    new DateTime(2026, 10, 28, 9, 0, 0, DateTimeKind.Utc),
                    new DateTime(2026, 10, 28, 9, 0, 0, DateTimeKind.Utc)
                },
                {
                    2, 1,
                    "Cómo elegir un color de pelo que favorezca tu tono de piel",
                    "como-elegir-un-color-de-pelo",
                    "¿Cálido, frío o neutro? Una prueba sencilla en casa hace mucho más fácil elegir un tono que te encante.",
                    "El tono que te favorece depende del subtono de la piel, no del color que viste en una foto. Frente a la luz del día, mira las venas de la muñeca: si tiran a verde, tu subtono es cálido; si tiran a azul, es frío; si no se decide, es neutro.\n\nEn piel cálida sientan bien el cobrizo, el dorado y el caramelo. En piel fría, el ceniza, el chocolate frío y los rubios sin oro. En neutra casi todo funciona si el contraste no es extremo.\n\nTrae una foto de un día en el que te gustó cómo te veías. En la cita probamos mechas cerca de la cara antes de comprometer todo el cabello.\n\nEl color se elige también según el mantenimiento. Un rubio platinado pide más visitas que un castaño con reflejos. Te lo decimos antes de empezar.",
                    "Maya Álvarez", "cabello, color",
                    "Published",
                    new DateTime(2026, 10, 21, 9, 0, 0, DateTimeKind.Utc),
                    new DateTime(2026, 10, 21, 9, 0, 0, DateTimeKind.Utc)
                },
                {
                    3, 3,
                    "Qué hace de verdad un facial y cada cuánto necesitas uno",
                    "que-hace-un-facial",
                    "De la limpieza a la extracción y la mascarilla: qué ocurre en cabina y cómo espaciar las visitas.",
                    "Un facial de salón no es una mascarilla de domingo. Empieza con una limpieza que quita protector solar y maquillaje, sigue con un exfoliante suave y, si hace falta, una extracción. Cierra con mascarilla, sérum y protector.\n\nLa piel con grasa o brotes suele agradecer una visita cada cuatro o seis semanas. La piel seca o sensible va mejor cada seis u ocho, con menos exfoliación.\n\nNo hace falta venir antes de un evento si la piel está irritada. Lo ideal es una semana antes, para que el enrojecimiento se vaya y el glow se quede.\n\nEntre visitas, limpia por la noche, hidrata y usa protector de día. El facial mantiene; la rutina de casa es la que cambia el mes.",
                    "Priya Nair", "facial, piel",
                    "Published",
                    new DateTime(2026, 10, 7, 9, 0, 0, DateTimeKind.Utc),
                    new DateTime(2026, 10, 7, 9, 0, 0, DateTimeKind.Utc)
                },
                {
                    4, 4,
                    "Cómo planear el ensayo de pelo y maquillaje de tu boda",
                    "ensayo-de-pelo-y-maquillaje-de-boda",
                    "Una cita de prueba quita las dudas. Trae fotos, el velo y el escote del vestido, y toma notas.",
                    "El ensayo existe para que el día de la boda no sea la primera vez que te ves con ese recogido y ese maquillaje. Reserva la prueba entre uno y tres meses antes, con el pelo en la longitud que tendrás.\n\nTrae fotos de referencias, el velo si ya lo tienes y una prenda con el mismo escote del vestido. El maquillaje se ve distinto según cuánto cuello y hombro quedan a la vista.\n\nAnota lo que te gusta y lo que no: más volumen en la coronilla, menos brillo en la frente, un labio más suave. Esas notas viajan con el equipo el día de la boda.\n\nSi hay madrinas o familia que se peina contigo, dínoslo en la prueba. El tiempo del día se calcula con esa lista, no con un hueco genérico.",
                    "Elena Brandt", "novias, cabello, maquillaje",
                    "Published",
                    new DateTime(2026, 9, 30, 9, 0, 0, DateTimeKind.Utc),
                    new DateTime(2026, 9, 30, 9, 0, 0, DateTimeKind.Utc)
                },
                {
                    5, 2,
                    "Maquillaje de diario en cinco minutos",
                    "maquillaje-de-diario-en-cinco-minutos",
                    "Sáltate la rutina larga. Una base ligera, un toque de color en las mejillas y una ceja peinada bastan casi todas las mañanas.",
                    "Cinco minutos dan para una cara despierta, no para una sesión de revista. La idea es unificar, subir un poco el color y salir.\n\nHidrata y, si tienes ojeras marcadas, un corrector solo ahí. Una base ligera con los dedos, donde haga falta, se funde mejor que una capa en toda la cara.\n\nColorete en la manzana de la mejilla y un poco hacia la sien. Peina la ceja con un gel. Máscara en las pestañas de arriba, una pasada.\n\nEl labio puede ser un bálsamo con color. Si un día tienes solo uno de estos pasos, que sea el colorete: es el que más cambia la cara con menos producto.",
                    "Sofía Marchetti", "maquillaje, productos",
                    "Published",
                    new DateTime(2026, 10, 14, 9, 0, 0, DateTimeKind.Utc),
                    new DateTime(2026, 10, 14, 9, 0, 0, DateTimeKind.Utc)
                }
            });

        var names = new[]
        {
            "Ana", "Lucía", "Carmen", "Nuria", "Marta", "Paula", "Irene", "Rosa",
            "Clara", "Inés", "Alba", "Nora", "Vera", "Elsa", "Laia", "Noa",
            "Aina", "Cora", "Lola", "Rita", "Gala", "Nia", "Ona", "Mar",
            "Eva", "Sol", "Lía", "Ada"
        };
        var notes = new[]
        {
            "Me vino genial, gracias.",
            "Lo probé esta semana y se nota.",
            "Justo lo que necesitaba leer.",
            "Lo compartí con mi hermana.",
            "Qué claro está explicado."
        };
        var counts = new[] { 4, 7, 9, 5, 3 };
        var days = new[]
        {
            new DateTime(2026, 10, 28, 12, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 10, 21, 12, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 10, 7, 12, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 9, 30, 12, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 10, 14, 12, 0, 0, DateTimeKind.Utc)
        };
        var commentId = 1;
        var reader = 0;
        for (var postId = 1; postId <= counts.Length; postId++)
        {
            for (var i = 0; i < counts[postId - 1]; i++)
            {
                migrationBuilder.InsertData(
                    table: "BlogComments",
                    columns: new[] { "Id", "PostId", "AuthorName", "Body", "CreatedAt" },
                    values: new object[]
                    {
                        commentId++,
                        postId,
                        names[reader % names.Length],
                        notes[i % notes.Length],
                        days[postId - 1].AddHours(i)
                    });
                reader++;
            }
        }
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "BlogComments");
        migrationBuilder.DropTable(name: "BlogPosts");
        migrationBuilder.DropTable(name: "BlogCategories");
        migrationBuilder.DropTable(name: "BlogSettings");
    }
}
