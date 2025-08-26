using System.Data;
using System.Data.SqlClient;

namespace Lesson_3_AsynchronousProgramming;

public class DataAccessWithClassicAsynchronous
{
    SqlConnection? conn = null;
    SqlDataAdapter? dataAdapter = null;
    DataSet? dataSet = null;
    DataTable? dataTable = null;

    public DataAccessWithClassicAsynchronous()
    {
        var connectionString = "Data Source=STHQ0118-01;Initial Catalog=Library;User ID=admin;Password=admin;Connect Timeout=30;";
        conn = new SqlConnection(connectionString);
    }


    public void Filter_Method()
    {
        try
        {
            var commandText = "SELECT * FROM Books;";

            var command = new SqlCommand()
            {
                CommandText = commandText,
                Connection = conn
            };

            dataAdapter = new SqlDataAdapter(command);

            dataSet = new DataSet();

            var sqlCommandBuilder = new SqlCommandBuilder(dataAdapter);


            dataAdapter.Fill(dataSet);

            // // Filter DataSet
            // using var dvm = new DataViewManager(dataSet);
            // 
            // dvm.DataViewSettings[dataSet.Tables[0]].RowFilter = "Id > 5";
            // //dvm.DataViewSettings[0].Sort = "Pages ASC";
            // 
            // DataView dataView = dvm.CreateDataView(dataSet.Tables[0]);



            // // Filter DataTable
            var dataView = dataSet.Tables[0].DefaultView;
            dataView.RowFilter = "Id > 5";


            ShowViewWithConsole(dataView);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
    }


    public void Transaction_Method()
    {
       SqlTransaction? transaction = null;

        try
        {
            conn.Open();

            transaction = conn.BeginTransaction();

            using SqlCommand command = conn.CreateCommand();

            // Command-da tranzaksiyani gostmek lazimdir ki Tranzaksiyani tanisin
            command.Transaction = transaction;

            command.CommandText = @"CREATE TABLE TestTransaction(Id int NOT NULL IDENTITY(1,1) PRIMARY KEY, Name nvarchar(20), Age int)";
            command.ExecuteNonQuery();

            command.CommandText = @"INSERT INTO TestTransaction VALUES('Kamran', 26)";
            command.ExecuteNonQuery();


            // Bilərəkdən sehv edək ki, Transaction rollback olsun.
            command.CommandText = @"INSERT INTO TestTransactionWRONG VALUES('Burhan', 15)";
            command.ExecuteNonQuery();

            transaction.Commit();

            Console.WriteLine("Commit");
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            transaction?.Rollback();
        }
        finally
        {
            conn?.Close();
        }

    }

    public void Async1()
    {
        // Thread nomresini gostermek 
        Console.WriteLine($"Main Thread: {Thread.CurrentThread.ManagedThreadId.ToString()}");


        using SqlCommand command = conn.CreateCommand();


        var commandText = "WAITFOR DELAY '00:00:4'; SELECT * FROM Books;";
        command.CommandText = commandText;
        command.CommandType = CommandType.Text;

        // Default 30-dur, əgər bizə vaxt çox lazım olsa bunu dəyişməliyik.
        command.CommandTimeout = 30;

        try
        {
            conn.Open();
            AsyncCallback callback = new AsyncCallback(GetDataCallBack);

            // Əlavə thread işi bu metodu çağırarkən başlayır:
            command.BeginExecuteReader(callback, command);

            // // Main thread-i dondururuq...
            // var ar = command.BeginExecuteReader();
            // command.EndExecuteReader(ar);

            Console.WriteLine("Added thread is working...");

           // Console.ReadKey();
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
    }


    // Delegate-dan dolayı Prototip belə olmalıdır. 
    private void GetDataCallBack(IAsyncResult result)
    {
        SqlDataReader? dataReader = null;

        try
        {
            using SqlCommand? command = result.AsyncState as SqlCommand;
            dataReader = command?.EndExecuteReader(result);

            dataTable = new DataTable();


            int line = 0;
            do
            {
                while (dataReader?.Read() ?? false)
                {
                    if (line == 0)
                    {
                        for (int i = 0; i < dataReader.FieldCount; i++)
                        {
                            dataTable.Columns.Add(dataReader.GetName(i));
                        }
                        line++;
                    }

                    DataRow row = dataTable.NewRow();
                    for (int i = 0; i < dataReader.FieldCount; i++)
                    {
                        row[i] = dataReader[i];
                    }
                    dataTable.Rows.Add(row);
                }

            } while (dataReader?.NextResult() ?? false);

            ShowTableWithConsole(dataTable);

            // Class Assinxron yeni Thread yaratdigini gormek
            Console.WriteLine($"Asinxron Thread: {Thread.CurrentThread.ManagedThreadId.ToString()}");
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
        finally
        {
            if (dataReader is not null && !dataReader.IsClosed)
                dataReader.Close();
        }
    }


    public void Async2()
    {

        SqlCommand comm = conn.CreateCommand();
        comm.CommandText = "WAITFOR DELAY '00:00:05'; SELECT * FROM Books;";


        try
        {
            conn.Open();

            IAsyncResult iar = comm.BeginExecuteReader();
            WaitHandle handle = iar.AsyncWaitHandle;



            // Əlavə thread-də hər hansı bir xəta baş verərsə, tətbiqin dondurulmaması üçün
            // vaxtı WaitOne() metodunda müəyyən edilmişdir.


            // Siz başa düşürsünüz ki, WaitOne() zəngi bloklanır və tətbiqimiz əsas mövzunun tamamlanmasını gözləyir.
            // Görünür ki, bu, çatışmazlıqdır. Ancaq bəzi hallarda əlavə mövzu tamamlanana qədər tətbiqin heç bir əlaqəsi yoxdur.


            // while (!iar.IsCompleted) { }


            if (handle.WaitOne(10000)) // Cvb gelene kimi thread bloklanir
            {
                GetData(comm, iar);
            }
            else
            {
                Console.WriteLine("TimeOut exceeded");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
    }


    private void GetData(SqlCommand command, IAsyncResult ia)
    {
        SqlDataReader? dataReader = null;

        try
        {
            dataReader = command.EndExecuteReader(ia);
            dataTable = new DataTable();

            int line = 0;

            do
            {
                while (dataReader.Read())
                {
                    if (line == 0)
                    {
                        for (int i = 0; i < dataReader.FieldCount; i++)
                        {
                            dataTable.Columns.Add(dataReader.GetName(i));
                        }
                        line++;
                    }

                    DataRow row = dataTable.NewRow();

                    for (int i = 0; i < dataReader.FieldCount; i++)
                    {
                        row[i] = dataReader[i];
                    }

                    dataTable.Rows.Add(row);
                }
            } while (dataReader.NextResult());


            ShowTableWithConsole(dataTable);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
        finally
        {
            if (dataReader is not null && !dataReader.IsClosed)
                dataReader.Close();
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

    private static void ShowViewWithConsole(DataView dataView)
    {
        // Columns ekrana çıxartmaq
        foreach (DataColumn Dcolumn in dataView.Table.Columns)
            Console.Write($"{Dcolumn.ColumnName,-15}");

        Console.WriteLine();

        // Rows ekrana çıxartmaq (filterlənmiş)
        foreach (DataRowView Drow in dataView)
        {
            foreach (var item in Drow.Row.ItemArray)
                Console.Write($"{item,-15}");
            Console.WriteLine();
        }
    }

}

