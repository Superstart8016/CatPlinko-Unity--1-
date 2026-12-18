using System;
using System.Collections.Generic;

class Verify
{
    static Playfield Field(int n)
    {
        var layout = new BoardLayout(n);
        var pegs = new List<PegData>();
        for (int row = 0; row < n - 1; row++)
        for (int col = 0; col < row + 2; col++)
            pegs.Add(new PegData(layout.X(row, col), layout.Y(row), layout.Radius));
        var wells = new float[n - 2];
        for (int i = 0; i < wells.Length; i++) wells[i] = layout.X(n - 2, i + 1);
        return new Playfield { pegs = pegs.ToArray(), wells = wells, pitch = layout.Pitch,
            radius = layout.CatRadius, entry = layout.Entry, startX = 304, startY = 10,
            gravity = 981f * .85f, elasticity = .8f, spread = .95f };
    }

    static void Main()
    {
        foreach (int n in new [] { 3, 7, 20 })
        {
            var f = Field(n);
            var bank = TrackBaker.Bake(f, "");
            Console.WriteLine(n + " | " + bank.Report);
            double max = 0;
            int runs = 0;
            for (int w=1; w<=n-2; w++)
            {
                if (!bank.Has(w)) throw new Exception("Missing well");
                foreach (var t in bank.groups[w-1].tracks)
                {
                    double exact = -1;
                    foreach (int fps in new [] { 30, 60, 144 })
                    {
                        var replay = new BallSimulation(f,t.x);
                        for (int frame=1; replay.Result==Outcome.Flying; frame++) replay.AdvanceTo((double)frame/fps);
                        if (replay.Well != w || (exact >= 0 && exact != replay.Time)) throw new Exception("Replay");
                        exact = replay.Time;
                        max = Math.Max(max, Math.Abs(t.duration-exact));
                        runs++;
                    }
                }
            }
            Console.WriteLine($"30/60/144 FPS: {runs} OK, max float error {max*1e6:F4} us");
            if (n==3 && Melody.Error(Melody.Demo(),bank)==null) throw new Exception("Missing note");
            if (n == 7)
            {
                var plan = Melody.Plan(Melody.Demo(),bank);
                bool inverted = false;
                double last = -1;
                foreach (var c in plan)
                {
                    if (c.hit < last) inverted = true;
                    last = c.hit;
                    var sim = new BallSimulation(f,c.track.x);
                    double now = Math.Ceiling(c.launch*60)/60;
                    while (sim.Result == Outcome.Flying) { sim.AdvanceTo(now-c.launch); if(sim.Result==Outcome.Flying) now+=1d/60; }
                    Console.WriteLine(c.Report(sim,now));
                    if (sim.Well!=c.well || Math.Abs(c.launch+sim.Time-c.hit)>.00001) throw new Exception("Note");
                }
                if (!inverted) throw new Exception("No overtaking");
                var rng = new Random(42);
                int[] counts = new int[6], outcomes = new int[5];
                for (int i = 0; i < 10000; i++)
                {
                    var s = new BallSimulation(f, f.Sample(rng.NextDouble()));
                    s.AdvanceTo(BallSimulation.Limit);
                    outcomes[(int)s.Result]++;
                    counts[s.Well]++;
                }
                Console.WriteLine("0=miss, 1..5 wells: " + string.Join(", ", counts));
                Console.WriteLine("flying, landed, stuck, escaped, timeout: " + string.Join(", ", outcomes));
            }
        }
    }
}
