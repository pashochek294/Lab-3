using System;
using System.Collections.Generic;

namespace InterpolationLab
{
    public class PointD
    {
        public double X { get; set; }
        public double Y { get; set; }

        public PointD(double x, double y)
        {
            X = x;
            Y = y;
        }
    }

    public abstract class Interpolation
    {
        public const double MinXDifference = 1e-9;

        public abstract double Calculate(IReadOnlyList<PointD> points, double x);

        protected int FindSegmentIndex(IReadOnlyList<PointD> points, double x)
        {
            ValidatePoints(points);

            int lastSegment = points.Count - 2;
            for (int i = 0; i < lastSegment; i++)
            {
                if (x <= points[i + 1].X)
                {
                    return i;
                }
            }

            return lastSegment;
        }

        public static void ValidatePoints(IReadOnlyList<PointD> points)
        {
            if (points == null || points.Count < 2)
            {
                throw new ArgumentException("Потрібно щонайменше дві опорні точки.");
            }

            for (int i = 0; i < points.Count - 1; i++)
            {
                double dx = points[i + 1].X - points[i].X;

                if (Math.Abs(dx) < MinXDifference)
                {
                    throw new ArgumentException("Однакові значення X у вузлах інтерполяції заборонені.");
                }

                if (dx < 0)
                {
                    throw new ArgumentException("Опорні точки мають бути впорядковані за зростанням X.");
                }
            }
        }
    }

    public sealed class LinearInterpolation : Interpolation
    {
        public override double Calculate(IReadOnlyList<PointD> points, double x)
        {
            int i = FindSegmentIndex(points, x);
            double x0 = points[i].X;
            double y0 = points[i].Y;
            double x1 = points[i + 1].X;
            double y1 = points[i + 1].Y;

            double t = (x - x0) / (x1 - x0);
            return y0 + t * (y1 - y0);
        }
    }

    public sealed class HermiteInterpolation : Interpolation
    {
        public override double Calculate(IReadOnlyList<PointD> points, double x)
        {
            int i = FindSegmentIndex(points, x);
            double x0 = points[i].X;
            double y0 = points[i].Y;
            double x1 = points[i + 1].X;
            double y1 = points[i + 1].Y;

            double dx = x1 - x0;
            double t = (x - x0) / dx;
            double t2 = t * t;
            double t3 = t2 * t;

            double m0 = CalculateSlope(points, i);
            double m1 = CalculateSlope(points, i + 1);

            double h00 = 2.0 * t3 - 3.0 * t2 + 1.0;
            double h10 = t3 - 2.0 * t2 + t;
            double h01 = -2.0 * t3 + 3.0 * t2;
            double h11 = t3 - t2;

            return h00 * y0 + h10 * dx * m0 + h01 * y1 + h11 * dx * m1;
        }

        private double CalculateSlope(IReadOnlyList<PointD> points, int index)
        {
            int last = points.Count - 1;

            if (index == 0)
            {
                return (points[1].Y - points[0].Y) / (points[1].X - points[0].X);
            }

            if (index == last)
            {
                return (points[last].Y - points[last - 1].Y) / (points[last].X - points[last - 1].X);
            }

            return (points[index + 1].Y - points[index - 1].Y) / (points[index + 1].X - points[index - 1].X);
        }
    }
}
