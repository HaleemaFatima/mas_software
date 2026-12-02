namespace Mas.Core;

public record CustomerRow(int Id, double Arrival, double Start, double Service, double End, double Wait, double InSystem, int Server, int Priority);
// Averages for each priority level (empty when priority is off)
public record PriorityStat(int Priority, int Customers, double Wq, double W);
public record EventRow(double Time, string Type, int Customer, int QueueLength, int BusyServers);
public record ServerUse(int Server, double Busy, double Idle, double Utilisation);
public record SimulationResult(CustomerRow[] Customers, EventRow[] Events, ServerUse[] Servers, PriorityStat[] Priorities,
    double Wq, double W, double Lq, double L, double Rho, double Duration);

// Discrete event simulation: one queue, c servers.
// Without priority: first come, first served (FCFS).
// With priority: the waiting customer with the highest priority (1 = highest) goes next;
// equal priorities go FCFS. Non-preemptive: a customer in service is never interrupted.
public static class Simulation
{
    // Servers work from 'opening'. Lq and L cover first arrival to last departure;
    // Rho covers opening (or first arrival, if later) to last departure.
    public static SimulationResult Run(double[] arrivals, double[] service, int c, double? openingTime = null, int[]? priority = null)
    {
        if (c < 1 || c > 500) throw new ArgumentException("Servers must be between 1 and 500.");
        if (arrivals.Length == 0 || arrivals.Length != service.Length)
            throw new ArgumentException("Each customer needs an arrival and a service time.");
        Dataset.InterArrivals(arrivals);    // checks the order
        if (service.Any(s => !(s >= 0 && s <= 1e9))) throw new ArgumentException("Service times must be between 0 and 1,000,000,000.");

        if (priority != null && (priority.Length != arrivals.Length || priority.Any(p => p < 1)))
            throw new ArgumentException("Each customer needs a priority of 1 or more.");

        int n = arrivals.Length;
        double opening = Math.Max(openingTime ?? arrivals[0], arrivals[0]);
        var rows = new CustomerRow[n];
        var events = new List<EventRow>();
        var queue = new List<int>();   // waiting customers, in arrival order
        var busy = new bool[c];

        // At equal times: departure (0), then opening (1), then arrival (2)
        var future = new PriorityQueue<(string Type, int Id, double Time), (double, int, int)>();
        for (int i = 0; i < n; i++) future.Enqueue(("Arrival", i, arrivals[i]), (arrivals[i], 2, i));
        if (opening > arrivals[0]) future.Enqueue(("Opening", -1, opening), (opening, 1, 0));

        while (future.TryDequeue(out var ev, out _))
        {
            double now = ev.Time;
            if (ev.Type == "Arrival") queue.Add(ev.Id);
            if (ev.Type == "Departure") busy[rows[ev.Id].Server - 1] = false;

            // Start service while someone waits and a server is free
            int free = Array.IndexOf(busy, false);
            while (now >= opening && queue.Count > 0 && free >= 0)
            {
                int id = NextCustomer(queue, priority);
                queue.Remove(id);
                double end = now + service[id];
                busy[free] = true;
                rows[id] = new(id + 1, arrivals[id], now, service[id], end, Formulas.Wait(now, arrivals[id]), Formulas.InSystem(end, arrivals[id]), free + 1, priority?[id] ?? 0);
                future.Enqueue(("Departure", id, end), (end, 0, id));
                free = Array.IndexOf(busy, false);
            }
            events.Add(new(now, ev.Type, ev.Id + 1, queue.Count, busy.Count(b => b)));
        }

        double last = rows.Max(r => r.End), duration = last - arrivals[0], open = last - opening;
        var servers = new ServerUse[c];
        for (int s = 1; s <= c; s++)
        {
            double used = rows.Where(r => r.Server == s).Sum(r => r.Service);
            servers[s - 1] = new(s, used, open - used, Formulas.Utilisation(used, open));
        }
        var byPriority = priority == null ? [] : rows.GroupBy(r => r.Priority).OrderBy(g => g.Key)
            .Select(g => new PriorityStat(g.Key, g.Count(), g.Average(r => r.Wait), g.Average(r => r.InSystem))).ToArray();
        return new(rows, events.ToArray(), servers, byPriority, rows.Average(r => r.Wait), rows.Average(r => r.InSystem),
            Formulas.TimeAverage(rows.Sum(r => r.Wait), duration), Formulas.TimeAverage(rows.Sum(r => r.InSystem), duration), servers.Average(s => s.Utilisation), duration);
    }

    // Who is served next: the first in line (FCFS), or the highest priority (lowest number)
    static int NextCustomer(List<int> queue, int[]? priority)
    {
        if (priority == null) return queue[0];
        int best = queue[0];
        foreach (int id in queue)
            if (priority[id] < priority[best]) best = id;   // "<" keeps FCFS for equal priorities
        return best;
    }
}
