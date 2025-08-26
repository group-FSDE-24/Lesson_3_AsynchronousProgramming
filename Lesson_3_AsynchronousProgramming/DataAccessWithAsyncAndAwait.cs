using System.Data.SqlClient;
using System.Data;

namespace Lesson_3_AsynchronousProgramming;

class DataAccessWithModern
{
    SqlConnection? conn = null;

    public DataAccessWithModern()
    {
        var connectionString = "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=Library;Integrated Security=True;Connect Timeout=30;Encrypt=False;";
        conn = new SqlConnection(connectionString);
    }


    private string SlowMethod(string file)
    {
        Thread.Sleep(3000);
        // reading file
        return $"File {file} is read";
    }


    private Task<string> SlowMethodAsync(string file)
    {
        return Task.Run(() =>
        {
            return SlowMethod(file);
        });
    }


    public async Task Test1Async()
    {
        // await keyword-u ile men Methoddan qayidan stringi goture bilerem
        string result = await SlowMethodAsync("BigFile.txt");

        // result = await SlowMethodAsync("BigFile.txt");
        // string result1 = await SlowMethodAsync("BigFile1.txt");
        // string result2 = await SlowMethodAsync("BigFile2.txt");

        Console.WriteLine(result);
        Console.ReadKey();
    }


    public async Task Read_Async_Method()
    {
        await conn.OpenAsync();

        SqlCommand command = conn.CreateCommand();
        command.CommandText = "WAITFOR DELAY '00:00:05';";
        command.CommandText += "SELECT * FROM Books;";


        DataTable dataTable = new DataTable();

        using SqlDataReader reader = await command.ExecuteReaderAsync();
        int line = 0;

        do
        {
            while (await reader.ReadAsync())
            {
                if (line == 0)
                {
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        dataTable.Columns.Add(reader.GetName(i));
                    }
                    line++;
                }

                DataRow row = dataTable.NewRow();

                for (int i = 0; i < reader.FieldCount; i++)
                    row[i] = await reader.GetFieldValueAsync<object>(i);

                dataTable.Rows.Add(row);
            }
        } while (reader.NextResult());

        ShowTableWithConsole(dataTable);

        await conn.CloseAsync();
        await reader.CloseAsync();
    }

    CancellationTokenSource cts = new();


    // Concelation Token -> Sorgu assinxron gedir ve meni yekunlasdirmaq isteyiremse istifade edirik
    // Yeni assinxron prosesin ortasinda Men sorgunu legv etmek isteyiremse ConcelationToken istifade edirem

    // CancellationToken
    private string SlowMethod1(string file, CancellationToken token)
    {
        Thread.Sleep(3000);

        //reading file
        token.ThrowIfCancellationRequested();
        return $"File {file} is read";
    }


    private Task<string> SlowMethodAsync1(string file, CancellationToken token)
    {
        return Task.Run(() =>
        {
            return SlowMethod1(file, token);
        });
    }






    public async Task Test2_Concelation()
    {
        try
        {
            // Cancel etmek ucun
            // cts.CancelAfter(TimeSpan.FromSeconds(2));

            string result = await SlowMethodAsync1("BigFile.txt", cts.Token);

            Console.WriteLine(result);
        }
        catch (OperationCanceledException ex)
        {
            Console.WriteLine(ex.Message);
        }
    }

    private static void ShowTableWithConsole(DataTable table)
    {
        // Columns ekrana cixartmaq
        foreach (DataColumn Dcolumn in table.Columns)
            Console.Write($"{Dcolumn.ColumnName,-15}");

        Console.WriteLine();

        // Rows ekrana cixartmaq
        foreach (DataRow Drow in table.Rows)
        {
            foreach (var item in Drow.ItemArray)
                Console.Write($"{item,-15}");
            Console.WriteLine();
        }
    }
}
