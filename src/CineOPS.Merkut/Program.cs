using System;
using System.Threading;
using System.Windows.Forms;

namespace CineOPS.Merkut
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            try
            {
                int workerMin, ioMin;
                ThreadPool.GetMinThreads(out workerMin, out ioMin);
                ThreadPool.SetMinThreads(Math.Max(workerMin, 32), Math.Max(ioMin, 32));
            }
            catch
            {
            }

            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm(args));
        }
    }
}
