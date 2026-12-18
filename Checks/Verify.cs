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
        var field = new Playfield { pegs = pegs.ToArray(), wells = wells, pitch = layout.Pitch,
            radius = layout.CatRadius, entry = layout.Entry, startX = 304, startY = 10,
            gravity = 981f * .85f, elasticity = .8f, spread = .95f };
        field.BuildGuides(layout);
        return field;
    }

    static double Distance(double x, double y, RailPoint[] points)
    {
        double best = double.MaxValue;
        for (int i=1; i<points.Length; i++)
        {
            var a = points[i-1];
            double dx = (double)points[i].x-a.x, dy = (double)points[i].y-a.y;
            double t = Math.Max(0, Math.Min(1, ((x-a.x)*dx+(y-a.y)*dy)/(dx*dx+dy*dy)));
            double u = x-a.x-t*dx, v = y-a.y-t*dy;
            best = Math.Min(best, u*u+v*v);
        }
        return Math.Sqrt(best);
    }

    static void Edges(Playfield f)
    {
        double gap = double.MaxValue;
        foreach (var p in f.pegs)
            gap = Math.Min(gap, Distance(p.x,p.y,f.left)-p.radius-2*f.radius);
        Console.WriteLine($"extra clearance {gap:F3} px");
        int left=0, right=0, stuck=0, timeout=0, escaped=0, edgeFailures=0;
        for (int i=0; i<2000; i++)
        {
            var sim = new BallSimulation(f,f.Sample((i+.5)/2000));
            bool l=false,r=false;
            for (int frame=1; sim.Result==Outcome.Flying; frame++)
            {
                sim.AdvanceTo(frame/240d);
                if (sim.Y < f.entry-35) continue;
                l |= sim.X < f.wells[0]-f.pitch;
                r |= sim.X > f.wells[f.wells.Length-1]+f.pitch;
                if (Distance(sim.X,sim.Y,sim.X<304 ? f.left : f.right)<f.radius-.001)
                    throw new Exception($"Rail penetration {sim.X} {sim.Y}");
            }
            if (sim.Result==Outcome.Landed) { if(l) left++; if(r) right++; }
            else
            {
                if(l || r) edgeFailures++;
                if(sim.Result==Outcome.Stuck) stuck++;
                if(sim.Result==Outcome.Timeout) timeout++;
                if(sim.Result==Outcome.Escaped) escaped++;
            }
        }
        Console.WriteLine($"2000 drops: left={left} right={right} stuck={stuck} timeout={timeout} escaped={escaped} edgeFailures={edgeFailures}");
        if (gap<0 || left==0 || right==0 || escaped>0 || stuck>0 || timeout>0 || edgeFailures>0) throw new Exception("Edge check");
    }

    static void CheckEndpoint()
    {
        // A vertical drop just beyond a horizontal segment must hit its round cap.
        var f = Field(3);
        f.pegs = new PegData[0];
        f.left = new [] { new RailPoint(100,100), new RailPoint(300,100) };
        f.right = new [] { new RailPoint(500,0), new RailPoint(500,400) };
        f.entry = 90;
        f.wells = new [] { 450f };
        var s = new BallSimulation(f,300 + f.radius*.5f);
        s.AdvanceTo(.45);
        if (s.X <= 300 + f.radius*.5f || s.Y >= 100) throw new Exception("Cap");
        Console.WriteLine("Rounded endpoint OK");
    }

    static void Distribution()
    {
        var field = Field(20);
        // The first peg is reached at 0.312042 s for this launch (c7ecb89).
        var probe = new BallSimulation(field, 294.430542f);
        probe.AdvanceTo(.30);
        if (Math.Abs(probe.Y - (10 + 833.85*.30*.30/2)) > .001)
            throw new Exception("Unexpected initial acceleration");
        probe.AdvanceTo(.32);
        if (Math.Abs(probe.X - 296.283414) > .05) throw new Exception("First bounce");
        var bins = new int[19];
        double firstExit = 0, flight = 0;
        int slow = 0;
        const int count = 10000;
        for (int i = 0; i < count; i++)
        {
            var sim = new BallSimulation(field, field.Sample((i+.5)/count));
            int frame = 0;
            while (sim.Y < 120 && sim.Result == Outcome.Flying)
                sim.AdvanceTo(++frame/60d);
            firstExit += frame/60d;
            if (frame > 90) slow++;
            sim.AdvanceTo(BallSimulation.Limit);
            flight += sim.Time;
            bins[sim.Well]++;
        }
        if (bins[0] != 0) throw new Exception("Unfinished free drops");
        Console.WriteLine($"20 mean to Y=120 {firstExit/count:F3}s, over 1.5s {slow}, mean flight {flight/count:F3}s");
        Console.WriteLine("0=miss, 1..18 wells: " + string.Join(", ",bins));
    }

    static void Main()
    {
        Distribution();
        CheckEndpoint();
        foreach (int n in new [] { 3, 7, 20 })
        {
            var f = Field(n);
            Edges(f);
            // Exact symmetry and previously failing dense-board launches.
            var starts = n == 20 ? new[] { f.startX, 294.430542f, 300.335236f, 304.732941f } : new[] { f.startX };
            foreach (float start in starts)
            {
                var baked = new BallSimulation(f, start);
                baked.AdvanceTo(BallSimulation.Limit);
                var replay = new BallSimulation(f, start);
                for (int i=1; replay.Result==Outcome.Flying; i++) replay.AdvanceTo(i/60d);
                if (baked.Result != Outcome.Landed || baked.Well != replay.Well || baked.Time != replay.Time)
                    throw new Exception("Settling contact at " + start);
                Console.WriteLine($"X={start:R} well={baked.Well} time={baked.Time:F6} replay OK");
            }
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
