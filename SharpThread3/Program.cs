using System;
using System.Collections.Generic;
using System.Threading;

namespace SharpThread3
{
    public class StorageManager
    {
        private readonly Semaphore _access;
        private readonly Semaphore _emptySpaces;
        private readonly Semaphore _availableItems;
        private readonly Queue<string> _storage;

        public StorageManager(int storageSize)
        {
            _access = new Semaphore(1, 1);
            
            _emptySpaces = new Semaphore(storageSize, storageSize);
            
            _availableItems = new Semaphore(0, storageSize);
            
            _storage = new Queue<string>();
        }

        public void AddItem(string item, int producerId)
        {
            _emptySpaces.WaitOne(); 
            _access.WaitOne();      
            
            _storage.Enqueue(item);
            Console.WriteLine($"[+] [Виробник {producerId}] додав {item}. У сховищі: {_storage.Count}");


            _access.Release();      
            _availableItems.Release(); 
        }

        public string TakeItem(int consumerId)
        {
            _availableItems.WaitOne(); 
            _access.WaitOne();        
            
            string item = _storage.Dequeue();
            Console.WriteLine($"[-] [Споживач {consumerId}] взяв {item}. У сховищі: {_storage.Count}");

            _access.Release();         
            _emptySpaces.Release();    

            return item;
        }
    }

    public class Producer
    {
        private readonly int _id;
        private readonly int _itemsToProduce;
        private readonly StorageManager _manager;

        public Producer(int id, int itemsToProduce, StorageManager manager)
        {
            _id = id;
            _itemsToProduce = itemsToProduce;
            _manager = manager;
        }

        public void Run()
        {
            for (int i = 0; i < _itemsToProduce; i++)
            {
                
                string item = $"Деталь_В{_id}_{i + 1}";
                _manager.AddItem(item, _id);
            }
        }
    }

    public class Consumer
    {
        private readonly int _id;
        private readonly int _itemsToConsume;
        private readonly StorageManager _manager;

        public Consumer(int id, int itemsToConsume, StorageManager manager)
        {
            _id = id;
            _itemsToConsume = itemsToConsume;
            _manager = manager;
        }

        public void Run()
        {
            for (int i = 0; i < _itemsToConsume; i++)
            {
                string item = _manager.TakeItem(_id);
                
                Thread.Sleep(new Random().Next(150, 300));
            }
        }
    }

    class Program
    {
        static void Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            int storageSize = 5;      
            int totalItems = 20;      
            int producersCount = 3;   
            int consumersCount = 2;   

            Console.WriteLine($"=== СТАРТ: Сховище={storageSize}, Продукція={totalItems}, Виробники={producersCount}, Споживачі={consumersCount} ===\n");

            StorageManager manager = new StorageManager(storageSize);
            List<Thread> threads = new List<Thread>();
            
            int[] producerWorkloads = DistributeWorkload(totalItems, producersCount);
            for (int i = 0; i < producersCount; i++)
            {
                Producer p = new Producer(i + 1, producerWorkloads[i], manager);
                Thread t = new Thread(p.Run);
                threads.Add(t);
                t.Start();
            }
            
            int[] consumerWorkloads = DistributeWorkload(totalItems, consumersCount);
            for (int i = 0; i < consumersCount; i++)
            {
                Consumer c = new Consumer(i + 1, consumerWorkloads[i], manager);
                Thread t = new Thread(c.Run);
                threads.Add(t);
                t.Start();
            }
            
            foreach (Thread t in threads)
            {
                t.Join(); 
            }

            Console.WriteLine("\n[Успіх] Усі потоки завершили роботу. Сховище пусте.");
            Console.ReadKey();
        }
        
        static int[] DistributeWorkload(int total, int workers)
        {
            int[] tasks = new int[workers];
            int baseCount = total / workers;
            int remainder = total % workers;

            for (int i = 0; i < workers; i++)
            {
                tasks[i] = baseCount + (i < remainder ? 1 : 0);
            }
            return tasks;
        }
    }
}