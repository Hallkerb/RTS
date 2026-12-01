using System;
using System.Collections.Generic;
using System.Diagnostics;

public class PriorityQueueBenchmarkTest
{
    public static void Run(int count = 10000)
    {
        var rng = new Random(42);
        var costs = new float[count];
        var values = new int[count];

        for (int i = 0; i < count; i++)
        {
            costs[i] = (float)(rng.NextDouble() * 1000.0);
            values[i] = i;
        }

        // 1. Тест Dequeue()
        var queueA = new FastPriorityQueue<int>(count);
        for (int i = 0; i < count; i++)
            queueA.Enqueue(costs[i], values[i]);

        var swA = Stopwatch.StartNew();
        float prevCostA = float.NegativeInfinity;
        int extractedA = 0;

        while (queueA.Count > 0)
        {
            var item = queueA.Dequeue();
            if (item.cost < prevCostA)
                throw new InvalidOperationException("Queue issue in Dequeue()");
            prevCostA = item.cost;
            extractedA++;
        }
        swA.Stop();

        // 2. Тест DequeueTwo()
        var queueB = new FastPriorityQueue<int>(count);
        for (int i = 0; i < count; i++)
            queueB.Enqueue(costs[i], values[i]);

        var swB = Stopwatch.StartNew();
        float prevCostB = float.NegativeInfinity;
        int extractedB = 0;

        while (queueB.Count > 0)
        {
            var item = queueB.DequeueB();
            if (item.cost < prevCostB)
                throw new InvalidOperationException("Queue issue in DequeueTwo()");
            prevCostB = item.cost;
            extractedB++;
        }
        swB.Stop();

        Console.WriteLine($"Dequeue():    {extractedA} elem, {swA.Elapsed.TotalMilliseconds:F3} ms");
        Console.WriteLine($"DequeueTwo(): {extractedB} elem, {swB.Elapsed.TotalMilliseconds:F3} ms");
    }
}
