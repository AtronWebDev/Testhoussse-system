using System;
using Microsoft.Data.SqlClient;

class Program
{
    static void Main()
    {
        string connString = "Data Source=.\\SQLEXPRESS;Initial Catalog=WeighCapture;Integrated Security=true;TrustServerCertificate=true;Encrypt=False";
        
        using (SqlConnection conn = new SqlConnection(connString))
        {
            try
            {
                conn.Open();
                Console.WriteLine("✓ Connected to database");
                
                // Check triggers
                string triggerQuery = @"
                    SELECT name FROM sys.triggers 
                    WHERE object_id IN (
                        SELECT object_id FROM sys.objects 
                        WHERE name IN ('tblSecondReading', 'TestHouses')
                    )";
                
                using (SqlCommand cmd = new SqlCommand(triggerQuery, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        Console.WriteLine("\nTriggers found:");
                        int triggerCount = 0;
                        while (reader.Read())
                        {
                            Console.WriteLine($"  - {reader[0]}");
                            triggerCount++;
                        }
                        if (triggerCount == 0)
                            Console.WriteLine("  ⚠ No triggers found!");
                    }
                }
                
                // Check data in SecondReading
                string secondReadingQuery = "SELECT COUNT(*) FROM [tblSecondReading]";
                using (SqlCommand cmd = new SqlCommand(secondReadingQuery, conn))
                {
                    int count = (int)cmd.ExecuteScalar();
                    Console.WriteLine($"\nSecondReading records: {count}");
                }
                
                // Check data in TestHouses
                string testHouseQuery = "SELECT COUNT(*) FROM [TestHouses]";
                using (SqlCommand cmd = new SqlCommand(testHouseQuery, conn))
                {
                    int count = (int)cmd.ExecuteScalar();
                    Console.WriteLine($"TestHouses records: {count}");
                }
                
                // Get trigger code
                string triggerCodeQuery = @"
                    SELECT name, OBJECT_DEFINITION(object_id) as code 
                    FROM sys.triggers 
                    WHERE name IN ('tr_InsertSecondReadingToTestHouse', 'tr_UpdateSecondReadingToTestHouse')";
                
                using (SqlCommand cmd = new SqlCommand(triggerCodeQuery, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        Console.WriteLine("\nTrigger Definitions:");
                        while (reader.Read())
                        {
                            Console.WriteLine($"\n{reader[0]}:");
                            string code = reader[1]?.ToString() ?? "NOT FOUND";
                            Console.WriteLine(code.Substring(0, Math.Min(200, code.Length)) + (code.Length > 200 ? "..." : ""));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error: {ex.Message}");
            }
        }
    }
}
