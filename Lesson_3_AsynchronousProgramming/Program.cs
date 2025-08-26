using Lesson_3_AsynchronousProgramming;

class Program
{
    //  static void Main(string[] args)
    //  {
    //      var app = new DataAccessWithClassicAsynchronous();
    // 
    //      // app.Filter_Method();
    //      // app.Transaction_Method();   
    //      // app.Async1();
    //      // app.Async2();
    //  }

    static async Task Main(string[] args)
    {
        var appModern = new DataAccessWithModern();

        // await appModern.Test1Async();
        // await appModern.Read_Async_Method();
        await appModern.Test2_Concelation();

    }
}