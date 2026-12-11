using Microsoft.Maui.Graphics;
using NavajaSuiza.Core.Models;

namespace NavajaSuiza_.NET10.Pages.Components;

/// <summary>Aguja analógica del afinador: arco, marcas de cents y aguja animada, coloreada por estado.</summary>
public class TunerGaugeView : GraphicsView, IDrawable
{
    private const string NeedleAnimation = "Needle";
    private const uint AnimationLength = 200;

    public static readonly BindableProperty CentsProperty = BindableProperty.Create(
        nameof(Cents), typeof(int), typeof(TunerGaugeView), 0, propertyChanged: OnCentsChanged);

    public static readonly BindableProperty StateProperty = BindableProperty.Create(
        nameof(State), typeof(TuningState), typeof(TunerGaugeView), TuningState.Silent, propertyChanged: OnStateChanged);

    private double _displayedCents;

    public int Cents
    {
        get => (int)GetValue(CentsProperty);
        set => SetValue(CentsProperty, value);
    }

    public TuningState State
    {
        get => (TuningState)GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    public TunerGaugeView()
    {
        Drawable = this;
        HeightRequest = 150;
    }

    private static void OnCentsChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is TunerGaugeView view)
            view.AnimateNeedle((int)newValue);
    }

    private static void OnStateChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is TunerGaugeView view)
            view.Invalidate();
    }

    private void AnimateNeedle(int target)
    {
        if (Math.Abs(target - _displayedCents) < 0.5)
            return;

        this.AbortAnimation(NeedleAnimation);
        var start = _displayedCents;

        new Animation(
            value =>
            {
                _displayedCents = value;
                Invalidate();
            },
            start,
            target,
            Easing.CubicInOut)
            .Commit(this, NeedleAnimation, length: AnimationLength);
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var cx = dirtyRect.Center.X;
        var cy = dirtyRect.Bottom - 30;   // reserva espacio para las etiquetas
        var radius = Math.Min(dirtyRect.Width / 2 - 16, dirtyRect.Height - 50);
        if (radius <= 10)
            return;

        var color = TunerPalette.ForState(State);

        // Arco de fondo.
        canvas.StrokeColor = TunerPalette.Silent;
        canvas.StrokeSize = 2;
        canvas.Alpha = 0.4f;
        DrawArc(canvas, cx, cy, radius, -60, 60, 6);
        canvas.Alpha = 1f;

        // Marcas: cada 10 grados, las mayores cada 30.
        for (var angle = -60; angle <= 60; angle += 10)
        {
            var major = angle % 30 == 0;
            var inner = radius - (major ? 16 : 8);

            var (x1, y1) = Point(cx, cy, inner, angle);
            var (x2, y2) = Point(cx, cy, radius, angle);

            canvas.StrokeColor = major ? color : TunerPalette.Silent;
            canvas.StrokeSize = major ? 3 : 1;
            canvas.DrawLine((float)x1, (float)y1, (float)x2, (float)y2);
        }

        // Aguja: ±50 cents = ±45 grados, interpolada por la animación.
        var clamped = Math.Clamp(_displayedCents, -50, 50);
        var needleAngle = clamped / 50.0 * 45.0;
        var (nx, ny) = Point(cx, cy, radius - 6, needleAngle);

        canvas.StrokeColor = color;
        canvas.StrokeSize = 4;
        canvas.StrokeLineCap = LineCap.Round;
        canvas.DrawLine(cx, cy, (float)nx, (float)ny);

        // Eje.
        canvas.FillColor = color;
        canvas.FillCircle(cx, cy, 7);

        // Etiquetas.
        canvas.FontColor = TunerPalette.Silent;
        canvas.FontSize = 11;
        const float labelWidth = 30;
        const float labelTop = 12;
        canvas.DrawString("-50", cx - (float)radius, cy + labelTop, labelWidth, 16, HorizontalAlignment.Center, VerticalAlignment.Top);
        canvas.DrawString("0", cx - labelWidth / 2, cy + labelTop, labelWidth, 16, HorizontalAlignment.Center, VerticalAlignment.Top);
        canvas.DrawString("+50", cx + (float)radius - labelWidth, cy + labelTop, labelWidth, 16, HorizontalAlignment.Center, VerticalAlignment.Top);
    }

    private static void DrawArc(ICanvas canvas, float cx, float cy, double radius, double start, double end, double step)
    {
        var previous = Point(cx, cy, radius, start);
        for (var angle = start + step; angle <= end; angle += step)
        {
            var current = Point(cx, cy, radius, angle);
            canvas.DrawLine((float)previous.X, (float)previous.Y, (float)current.X, (float)current.Y);
            previous = current;
        }
    }

    /// <summary>Punto sobre el arco: 0° apunta hacia arriba y los negativos a la izquierda.</summary>
    private static (double X, double Y) Point(float cx, float cy, double radius, double angleDegrees)
    {
        var radians = angleDegrees * Math.PI / 180;
        return (cx + radius * Math.Sin(radians), cy - radius * Math.Cos(radians));
    }
}
