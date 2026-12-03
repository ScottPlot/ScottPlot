using SkiaSharp;

namespace ScottPlotTests.RenderTests;

class MultiPlotTests
{
    [Test]
    public void Test_Multiplot_Default()
    {
        Multiplot mp = new();

        for (int i = 0; i < 3; i++)
        {
            Plot plot = new();
            var sig = plot.Add.Signal(Generate.Sin());
            sig.Color = Colormap.Default.GetColor(i, 3);
            sig.LineWidth = 5;
            mp.AddPlot(plot);
        }

        mp.SaveTestImage();
    }

    [Test]
    public void Test_Multiplot_ScaleFactor_AppliedPerPlot()
    {
        // Each subplot scales the shared canvas while it renders. That scale must not carry over to the
        // next subplot, otherwise subplot N is drawn at the product of all scale factors so far.
        
        Plot plot1 = new() { ScaleFactor = 2 };
        Plot plot2 = new() { ScaleFactor = 1.5 };

        Multiplot mp = new(plot1) { Layout = new ScottPlot.MultiplotLayouts.Columns() };
        mp.AddPlot(plot2);

        // record the canvas transform each plot draws with, and its figure rectangle (in its own scaled units)
        List<(Plot Plot, SKMatrix Matrix, SKRect FigureRect)> renders = [];
        foreach (Plot plot in new[] { plot1, plot2 })
        {
            plot.RenderManager.RenderStarting += (s, rp) =>
                renders.Add((rp.Plot, rp.Canvas.TotalMatrix, rp.ScaledFigureRect.ToSKRect()));
        }

        using SKBitmap bmp = new(800, 400);
        using SKCanvas canvas = new(bmp);
        mp.Render(canvas, new PixelRect(0, 800, 400, 0));
        bmp.SaveTestImage();

        // each plot must draw at its own scale factor, into the half of the figure the layout gave it
        (Plot Plot, SKRect SubplotRect)[] expected =
        [
            (plot1, new SKRect(0, 0, 400, 400)),
            (plot2, new SKRect(400, 0, 800, 400)),
        ];

        foreach ((Plot plot, SKRect subplotRect) in expected)
        {
            var plotRenders = renders.Where(x => x.Plot == plot).ToList();
            plotRenders.Should().NotBeEmpty();

            foreach ((_, SKMatrix matrix, SKRect figureRect) in plotRenders)
            {
                matrix.ScaleX.Should().BeApproximately((float)plot.ScaleFactor, 1e-6f);
                matrix.ScaleY.Should().BeApproximately((float)plot.ScaleFactor, 1e-6f);

                SKRect drawnRect = matrix.MapRect(figureRect);
                drawnRect.Left.Should().BeApproximately(subplotRect.Left, 1e-3f);
                drawnRect.Top.Should().BeApproximately(subplotRect.Top, 1e-3f);
                drawnRect.Right.Should().BeApproximately(subplotRect.Right, 1e-3f);
                drawnRect.Bottom.Should().BeApproximately(subplotRect.Bottom, 1e-3f);
            }
        }

        // the canvas scaling should be reset (identity) at the end of the render
        canvas.TotalMatrix.ScaleX.Should().Be(1f);
        canvas.TotalMatrix.ScaleY.Should().Be(1f);
    }
}
