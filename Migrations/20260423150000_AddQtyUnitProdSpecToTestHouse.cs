using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TesthousApp.Migrations
{
    /// <inheritdoc />
    public partial class AddQtyUnitProdSpecToTestHouse : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add the three new columns
            migrationBuilder.AddColumn<string>(
                name: "qty",
                table: "TestHouses",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "unit",
                table: "TestHouses",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "prodspec",
                table: "TestHouses",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            // Recreate the insert trigger to handle new columns
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS tr_InsertSecondReadingToTestHouse;");
            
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
                     firstreadingmass, netmass, weighmode, userid, qty, unit, prodspec, CreatedAt, UpdatedAt)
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
                        NULL,
                        NULL,
                        NULL,
                        GETDATE(),
                        GETDATE()
                    FROM inserted i
                    WHERE NOT EXISTS (SELECT 1 FROM [TestHouses] WHERE ordernumber = i.ordernumber);
                END;
            ");

            // Recreate the update trigger to handle new columns
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS tr_UpdateSecondReadingToTestHouse;");
            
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
            // Drop the recreated triggers
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS tr_UpdateSecondReadingToTestHouse;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS tr_InsertSecondReadingToTestHouse;");

            // Drop columns
            migrationBuilder.DropColumn(
                name: "prodspec",
                table: "TestHouses");

            migrationBuilder.DropColumn(
                name: "unit",
                table: "TestHouses");

            migrationBuilder.DropColumn(
                name: "qty",
                table: "TestHouses");

            // Recreate original triggers without new columns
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
    }
}
