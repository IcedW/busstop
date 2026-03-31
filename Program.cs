namespace busstop
{
    using System;
    using System.Threading;

    class PassengerStop
    {
        private int passengers = 0;
        private readonly object lockObj = new object();

        public void AddPassengers(int count)
        {
            lock (lockObj)
            {
                passengers += count;
                Console.WriteLine("arrived " + count + "total" + passengers);
                Monitor.PulseAll(lockObj);
            }
        }

        public int GetPassengers()
        {
            lock (lockObj)
            {
                return passengers;
            }
        }

        public int TakePassengers(int count)
        {
            lock (lockObj)
            {
                int taken = Math.Min(passengers, count);
                passengers -= taken;
                return taken;
            }
        }

        public void WaitForPassengers()
        {
            lock (lockObj)
            {
                while (passengers == 0)
                {
                    Monitor.Wait(lockObj);
                }
            }
        }
    }

    class Program
    {
        static PassengerStop stop = new PassengerStop();
        static Semaphore boardingSemaphore = new Semaphore(3, 3);

        static int boardedCount = 0;
        static object boardingLock = new object();

        static void Main()
        {
            Thread dispatcher = new Thread(Dispatcher);
            Thread bus = new Thread(Bus);

            dispatcher.Start();
            bus.Start();

            dispatcher.Join();
            bus.Join();
        }

        static void Dispatcher()
        {
            Random rand = new Random();

            while (true)
            {
                Thread.Sleep(rand.Next(2000, 4000));
                int count = rand.Next(1, 8);
                stop.AddPassengers(count);
            }
        }

        static void Bus()
        {
            int capacity = 20;

            while (true)
            {
                stop.WaitForPassengers();

                Console.WriteLine("\nbus1");

                int waiting = stop.GetPassengers();
                int toTake = Math.Min(waiting, capacity);

                boardedCount = 0;

                for (int i = 0; i < toTake; i++)
                {
                    new Thread(PassengerBoarding).Start();
                }

                lock (boardingLock)
                {
                    while (boardedCount < toTake)
                    {
                        Monitor.Wait(boardingLock);
                    }
                }

                int taken = stop.TakePassengers(toTake);

                Console.WriteLine($"taken {taken} left: {stop.GetPassengers()}\n");

                Thread.Sleep(2000);
            }
        }

        static void PassengerBoarding()
        {
            boardingSemaphore.WaitOne();
            Thread.Sleep(500);

            boardingSemaphore.Release();

            lock (boardingLock)
            {
                boardedCount++;
                Monitor.PulseAll(boardingLock);
            }
        }
    }
}
