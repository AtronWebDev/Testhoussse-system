using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TesthousApp.Migrations
{
    /// <inheritdoc />
    public partial class UpdateTestHouseSchemaToMatchSecondReading : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Drop existing triggers
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS tr_UpdateSecondReadingToTestHouse;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS tr_InsertSecondReadingToTestHouse;");

            // Drop existing table
            migrationBuilder.DropTable(name: "TestHouses");

            // Create new TestHouses table with correct schema
            migrationBuilder.CreateTable(
                name: "TestHouses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ordernumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    productcode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    size = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    length = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    productreportnumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    location = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    drumnumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    mrnnumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    mass = table.Column<double>(type: "float", nullable: true),
                    transactiondate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    transactiontime = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    firstreadingmass = table.Column<double>(type: "float", nullable: true),
                    netmass = table.Column<double>(type: "float", nullable: true),
                    weighmode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    userid = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    shiftname = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    transactionnumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TestHouses", x => x.Id);
                });

            // Create index on ordernumber
            migrationBuilder.CreateIndex(
                name: "IX_TestHouses_ordernumber",
                table: "TestHouses",
                column: "ordernumber");

            // Create trigger to insert into TestHouses when SecondReading is inserted
            migrationBuilder.Sql(@"
                CREATE TRIGGER tr_InsertSecondReadingToTestHouse
                ON [tblSecondReading]
                AFTER INSERT
                AS
                BEGIN
                    SET NOCOUNT ON;
                    
                    INSERT INTO [TestHouses] 
                    (ordernumber, productcode, size, length, productreportnumber, location, 
                     drumnumber, mrnnumber, mass, transactiondate, transactiontime, 
                     firstreadingmass, netmass, weighmode, userid, CreatedAt, UpdatedAt)
                    SELECT 
                        i.ordernumber,
                        i.productcode,
                        i.size,
                        i.length,
                        i.productreportnumber,
                        i.location,
                        i.drumnumber,
                        i.mrnnumber,
                        i.mass,
                        i.transactiondate,
                        i.transactiontime,
                        i.firstreadingmass,
                        i.netmass,
                        i.weighmode,
                        i.userid,
                        GETDATE(),
                        GETDATE()
                    FROM inserted i
                    WHERE NOT EXISTS (SELECT 1 FROM [TestHouses] WHERE ordernumber = i.ordernumber);
                END;
            ");

            // Create trigger to update TestHouses when SecondReading is updated
            migrationBuilder.Sql(@"
                CREATE TRIGGER tr_UpdateSecondReadingToTestHouse
                ON [tblSecondReading]
                AFTER UPDATE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    
                    UPDATE [TestHouses]
                    SET 
                        productcode = i.productcode,
                        size = i.size,
                        length = i.length,
                        productreportnumber = i.productreportnumber,
                        location = i.location,
                        drumnumber = i.drumnumber,
                        mrnnumber = i.mrnnumber,
                        mass = i.mass,
                        transactiondate = i.transactiondate,
                        transactiontime = i.transactiontime,
                        firstreadingmass = i.firstreadingmass,
                        netmass = i.netmass,
                        weighmode = i.weighmode,
                        userid = i.userid,
                        UpdatedAt = GETDATE()
                    FROM inserted i
                    WHERE [TestHouses].ordernumber = i.ordernumber;
                END;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Drop triggers
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS tr_UpdateSecondReadingToTestHouse;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS tr_InsertSecondReadingToTestHouse;");

            // Drop table
            migrationBuilder.DropTable(name: "TestHouses");

            // Recreate old table (optional - only if you want to rollback completely)
            migrationBuilder.CreateTable(
                name: "TestHouses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ordernumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    OrderName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ProdCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    DrumNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Qty = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Unit = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Gross = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Tare = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Nett = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ProdSpec = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TransferDate = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Shift = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TransactionNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TestHouses", x => x.Id);
                });
        }
    }
}
