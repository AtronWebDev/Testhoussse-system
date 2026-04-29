using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TesthousApp.Migrations
{
    /// <inheritdoc />
    public partial class AddSecondReadingForeignKeyAndTrigger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add OrderNumber column to TestHouses table
            migrationBuilder.AddColumn<string>(
                name: "OrderNumber",
                table: "TestHouses",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            // Create trigger to insert into TestHouses when SecondReading is inserted
            migrationBuilder.Sql(@"
                CREATE TRIGGER tr_InsertSecondReadingToTestHouse
                ON [tblSecondReading]
                AFTER INSERT
                AS
                BEGIN
                    SET NOCOUNT ON;
                    
                    INSERT INTO [TestHouses] 
                    (OrderNumber, OrderName, ProdCode, DrumNo, TransferDate, CreatedAt)
                    SELECT 
                        i.ordernumber,
                        i.ordernumber,
                        i.productcode,
                        i.drumnumber,
                        CAST(i.transactiondate AS nvarchar(max)),
                        GETDATE()
                    FROM inserted i
                    WHERE NOT EXISTS (SELECT 1 FROM [TestHouses] WHERE OrderNumber = i.ordernumber);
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
                        OrderName = i.ordernumber,
                        ProdCode = i.productcode,
                        DrumNo = i.drumnumber,
                        TransferDate = CAST(i.transactiondate AS nvarchar(max)),
                        CreatedAt = GETDATE()
                    FROM inserted i
                    WHERE [TestHouses].OrderNumber = i.ordernumber;
                END;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Drop triggers
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS tr_UpdateSecondReadingToTestHouse;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS tr_InsertSecondReadingToTestHouse;");

            // Drop column
            migrationBuilder.DropColumn(
                name: "OrderNumber",
                table: "TestHouses");
        }
    }
}

