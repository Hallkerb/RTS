using System.Collections.Generic;

public class FastPriorityQueue<T>
{
    private List<(float cost, T element)> elements;

    public int Count => elements.Count;

    public void Enqueue(float cost, T element)
    {
        elements.Add((cost, element));
        int i = elements.Count - 1;

        while (i > 0)
        {
            int parent = (i - 1) / 2;
            if (elements[i].cost >= elements[parent].cost) break;
            
            var temp = elements[i];
            elements[i] = elements[parent];
            elements[parent] = temp;
            i = parent;
        }
    }

    public (float cost, T element) Dequeue()
    {
        var result = elements[0];
        int lastIndex = elements.Count - 1;
        elements[0] = elements[lastIndex];
        elements.RemoveAt(lastIndex);

        lastIndex--;
        int i = 0;

        while (true)
        {
            int left = i * 2 + 1;
            int right = i * 2 + 2;
            int smallest = i;

            if (left <= lastIndex && elements[left].cost < elements[smallest].cost) smallest = left;
            if (right <= lastIndex && elements[right].cost < elements[smallest].cost) smallest = right;

            if (smallest == i) break;

            var temp = elements[i];
            elements[i] = elements[smallest];
            elements[smallest] = temp;
            i = smallest;
        }

        return result;
    }

    public (float cost, T element) DequeueB()
    {
        int lastIndex = elements.Count - 1;
        var result = elements[0];

        if (lastIndex > 0)
        {
            var current = elements[lastIndex];
            float currentCost = current.cost;
            elements.RemoveAt(lastIndex);
            lastIndex--;

            int i = 0;
            while (true)
            {
                int left = (i << 1) + 1;
                if (left > lastIndex)
                    break;

                int child = left;
                int right = left + 1;

                if (right <= lastIndex && elements[right].cost < elements[left].cost)
                    child = right;

                if (elements[child].cost >= currentCost)
                    break;

                elements[i] = elements[child];
                i = child;
            }

            elements[i] = current;
        }
        else
        {
            elements.RemoveAt(0);
        }

        return result;
    }

    public bool TryDequeue(out (float cost, T element) result)
    {
        if (elements.Count < 1) 
        {
            result = (default, default);
            return false;
        }

        result = elements[0];
        int lastIndex = elements.Count - 1;
        elements[0] = elements[lastIndex];
        elements.RemoveAt(lastIndex);

        lastIndex--;
        int i = 0;

        while (true)
        {
            int left = i * 2 + 1;
            int right = i * 2 + 2;
            int smallest = i;

            if (left <= lastIndex && elements[left].cost < elements[smallest].cost) smallest = left;
            if (right <= lastIndex && elements[right].cost < elements[smallest].cost) smallest = right;

            if (smallest == i) break;

            var temp = elements[i];
            elements[i] = elements[smallest];
            elements[smallest] = temp;
            i = smallest;
        }

        return true;
    }

    public void Clear() => elements.Clear();

    public FastPriorityQueue(int capacity = 0)
    {
        elements = new List<(float cost, T element)>(capacity);
    }
}
