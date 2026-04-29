using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TesthousApp.Migrations
{
    /// <inheritdoc />
    public partial class PopulateTestHousesWithExistingSecondReadingData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Populate TestHouses with all existing SecondReading data
            migrationBuilder.Sql(@"
                INSERT INTO [TestHouses] 
                (ordernumber, productcode, size, length, productreportnumber, location, 
                 drumnumber, mrnnumber, mass, transactiondate, transactiontime, 
                 firstreadingmass, netmass, weighmode, userid, CreatedAt, UpdatedAt)
                SELECT 
                    sr.ordernumber,
                    sr.productcode,
                    sr.size,
                    sr.length,
                    sr.productreportnumber,
                    sr.location,
                    sr.drumnumber,
                    sr.mrnnumber,
                    sr.mass,
                    sr.transactiondate,
                    sr.transactiontime,
                    sr.firstreadingmass,
                    sr.netmass,
                    sr.weighmode,
                    sr.userid,
                    GETDATE(),
                    GETDATE()
                FROM [tblSecondReading] sr
                WHERE NOT EXISTS (SELECT 1 FROM [TestHouses] th WHERE th.ordernumber = sr.ordernumber);
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Delete all populated data
            migrationBuilder.Sql(@"
                DELETE FROM [TestHouses] 
                WHERE ordernumber IN (SELECT ordernumber FROM [tblSecondReading])
            ");
        }
    }
}
