using AForge.Math;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Visualizzatore_Guanto_San_Raffaele
{
    public static class ListExtensions
    {


        public static List<double> DFTMagnitude(this List<InstantValue> values)
        {
            Complex[] complexDataArray = (from tmp in values select new Complex(tmp.Value, 0)).ToArray();
            FourierTransform.DFT(complexDataArray, FourierTransform.Direction.Forward);
            return (from tmp in complexDataArray select Math.Sqrt(tmp.Re * tmp.Re + tmp.Im * tmp.Im)).ToList();
        }

        public static int FindMinIdx(this List<InstantValue> values, int from, int to)
        {
            int index = from;
            for (int i = from; i <= to; i++)
            {
                if (values[i].Value < values[index].Value)
                {
                    index = i;
                }
            }

            return index;
        }

        public static InstantValue FindMin(this List<InstantValue> values)
        {
            return FindMin(values, 0, values.Count - 1);
        }

        public static InstantValue FindMin(this List<InstantValue> values, int from, int to)
        {
            int index = from;
            for (int i = from; i <= to; i++)
            {
                if (values[i].Value < values[index].Value)
                {
                    index = i;
                }
            }

            return values[index];// new InstantValue(values[index].Time_ms, values[index].Value);
        }

        public static InstantValue FindMax(this List<InstantValue> values)
        {
            return FindMax(values, 0, values.Count - 1);
        }


        public static InstantValue FindMax(this List<InstantValue> values, int from, int to)
        {
            int index = from;
            for (int i = from; i <= to; i++)
            {
                if (values[i].Value > values[index].Value)
                {
                    index = i;
                }
            }
            return values[index];//new InstantValue(values[index].Time_ms, values[index].Value);
        }

        public static int FindMaxIdx(this List<InstantValue> values, int from, int to)
        {
            int index = from;
            for (int i = from; i <= to; i++)
            {
                if (values[i].Value > values[index].Value)
                {
                    index = i;
                }
            }
            return index;
        }

        public static List<double> ExtraxtValues(this List<InstantValue> list)
        {
            return list.Select(e => e.Value).ToList();
        }

        public static List<double> ExtraxtAmplitudeValues(this List<SingleGesture> list)
        {
            return list.Select(e => e.Amplitude).ToList();
        }

        public static List<double> ExtraxtSpeedValues(this List<SingleGesture> list)
        {
            return list.Select(e => e.Speed).ToList();
        }

        public static List<double> ExtraxtDurationValues(this List<SingleGesture> list)
        {
            return list.Select(e => e.Durata).ToList();
        }


        public static InstantValue Last(this List<InstantValue> list)
        {
            if(list.Count > 0)
            {
                return list[list.Count - 1];
            }
            else
            {
                return default;
            }
        }



        /// <summary>
        /// Regressione lineare di una serie di valori
        /// I valori sono posizionati nelle ascisse all'interno di un intervallo 0-100
        /// </summary>
        /// <param name="yVals"></param>
        /// <param name="rSquared"></param>
        /// <param name="yIntercept"></param>
        /// <param name="slope"></param>
        public static void LinearRegression(
          this IEnumerable<double> values,
          out double rSquared,
          out double yIntercept,
          out double slope)
        {

            List<double> yVals = values.ToList();
            double[] yVals2 = new double[yVals.Count];
            double[] xVals = new double[yVals.Count];
            for (int i = 0; i < yVals.Count; i++)
            {
                xVals[i] = i / (double)yVals.Count * 100;
                yVals2[i] = Math.Abs(yVals[i]);
            }

            LinearRegression(xVals, yVals2, out rSquared, out yIntercept, out slope);


        }




        /// <summary>
        /// Fits a line to a collection of (x,y) points.
        /// </summary>
        /// <param name="xVals">The x-axis values.</param>
        /// <param name="yVals">The y-axis values.</param>
        /// <param name="rSquared">The r^2 value of the line.</param>
        /// <param name="yIntercept">The y-intercept value of the line (i.e. y = ax + b, yIntercept is b).</param>
        /// <param name="slope">The slop of the line (i.e. y = ax + b, slope is a).</param>
        public static void LinearRegression(
            double[] xVals,
            double[] yVals,
            out double rSquared,
            out double yIntercept,
            out double slope)
        {
            if (xVals.Length != yVals.Length)
            {
                throw new Exception("Input values should be with the same length.");
            }

            double sumOfX = 0;
            double sumOfY = 0;
            double sumOfXSq = 0;
            double sumOfYSq = 0;
            double sumCodeviates = 0;

            for (var i = 0; i < xVals.Length; i++)
            {
                var x = xVals[i];
                var y = yVals[i];
                sumCodeviates += x * y;
                sumOfX += x;
                sumOfY += y;
                sumOfXSq += x * x;
                sumOfYSq += y * y;
            }

            var count = xVals.Length;
            var ssX = sumOfXSq - ((sumOfX * sumOfX) / count);
            var ssY = sumOfYSq - ((sumOfY * sumOfY) / count);

            var rNumerator = (count * sumCodeviates) - (sumOfX * sumOfY);
            var rDenom = (count * sumOfXSq - (sumOfX * sumOfX)) * (count * sumOfYSq - (sumOfY * sumOfY));
            var sCo = sumCodeviates - ((sumOfX * sumOfY) / count);

            var meanX = sumOfX / count;
            var meanY = sumOfY / count;
            var dblR = rNumerator / Math.Sqrt(rDenom);

            rSquared = dblR * dblR;
            yIntercept = meanY - ((sCo / ssX) * meanX);
            slope = sCo / ssX;
        }


        public static double StdDev(this IEnumerable<double> values)
        {
            // Get the mean.
            double mean = values.Sum() / values.Count();

            // Get the sum of the squares of the differences
            // between the values and the mean.
            var squares_query =
                from double value in values
                select (value - mean) * (value - mean);
            double sum_of_squares = squares_query.Sum();

            return Math.Sqrt(sum_of_squares / values.Count());
        }
    }

    
}
