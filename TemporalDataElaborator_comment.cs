// Decompiled with JetBrains decompiler
// Type: Visualizzatore.TemporalDataElaborator
// Assembly: Visualizzatore, Version=2.6.2.0, Culture=neutral, PublicKeyToken=null


using System;
using System.Collections.Generic;
using System.Linq;

namespace Visualizzatore
{
  public class TemporalDataElaborator
  {
    private List<ChunkCalcParameters> chunkParameters;

    public List<InstantValue> Values { get; private set; }

    public List<InstantValue> InstantAngleRealTimeAvg { get; private set; }

    public List<int> IndexIntersection { get; private set; }

    public List<InstantValue> MaxValues { get; private set; }

    public List<InstantValue> MinValues { get; private set; }

    public List<SingleGesture> ListaGesti { get; private set; }

// Global minimum angle detected in the current sequence.
    public double MinAngle { get; private set; }

// Global maximum angle detected in the current sequence.
    public double MaxAngle { get; private set; }

    public TemporalDataElaborator(
      Config config,
      List<InstantValue> values,
      float mainFreqDivider,
      float filterThreshold,
      float minGestureThreshold)
    {
      this.Values = values;
      this.chunkParameters = Tools.GetChunkParameters(config, this.Values);
      this.CalculateInstantAngleAvg();
      this.FindIntersections(mainFreqDivider);
      this.FindMinMax();
      this.RetrieveGesture(filterThreshold, minGestureThreshold);
    }

    private void CalculateInstantAngleAvg()
    {
      this.InstantAngleRealTimeAvg = new List<InstantValue>();
      List<double> source = new List<double>();
      int index1 = 0;
      int numSamplesToAvg = this.chunkParameters[0].NumSamplesToAvg;
      for (int index2 = 0; index2 < this.Values.Count; ++index2)
      {
        if (index2 > this.chunkParameters[index1].End)
        {
          ++index1;
          if (index1 < this.chunkParameters.Count)
            numSamplesToAvg = this.chunkParameters[index1].NumSamplesToAvg;
          else
            continue;
        }
        InstantValue instantValue = this.Values[index2];
        while (source.Count > numSamplesToAvg)
          source.RemoveAt(0);
        source.Add(instantValue.Value);
        this.InstantAngleRealTimeAvg.Add(new InstantValue(instantValue.Time_ms, source.Average()));
      }
      this.InstantAngleRealTimeAvg.Select<InstantValue, double>((Func<InstantValue, double>) (x => x.Value)).ToList<double>();
    }

// mainFreqDivider: GUI parameter "Period divisor".
// Used to define the minimum allowed time distance between two consecutive crossings.

    private void FindIntersections(float divider)
    {
      this.IndexIntersection = new List<int>();
      bool flag = true;
      int index1 = 0;

      // Minimum time gap between two consecutive intersections.
      // This value depends on the main frequency and the GUI "Period divisor" parameter.

      int num = (int) (1000.0 / this.chunkParameters[0].MainFrequency / (double) divider);
      for (int index2 = 0; index2 < this.InstantAngleRealTimeAvg.Count; ++index2)
      {
        if (index2 >= this.chunkParameters[index1].End)
        {
          ++index1;
          if (index1 < this.chunkParameters.Count)
            num = (int) (1000.0 / this.chunkParameters[index1].MainFrequency / (double) divider);
          else
            continue;
        }
        if (flag)
        {
          if (this.Values[index2].Value >= this.InstantAngleRealTimeAvg[index2].Value)
          {
            flag = false;
            if (this.IndexIntersection.Count > 0)
            {
              if (this.Values[index2].Time_ms - this.Values[this.IndexIntersection[this.IndexIntersection.Count - 1]].Time_ms > (double) num)
                this.IndexIntersection.Add(index2);
            }
            else
              this.IndexIntersection.Add(index2);
          }
        }
        else if (this.Values[index2].Value <= this.InstantAngleRealTimeAvg[index2].Value)
        {
          flag = true;
          if (this.IndexIntersection.Count > 0)
          {
            if (this.Values[index2].Time_ms - this.Values[this.IndexIntersection[this.IndexIntersection.Count - 1]].Time_ms > (double) num)
              this.IndexIntersection.Add(index2);
          }
          else
            this.IndexIntersection.Add(index2);
        }
      }
    }

    private void FindMinMax()
    {
      this.MaxValues = new List<InstantValue>();
      this.MinValues = new List<InstantValue>();
      this.ListaGesti = new List<SingleGesture>();
      TemporalDataElaborator.ValueType valueType = TemporalDataElaborator.ValueType.max;
      for (int index1 = 0; index1 < this.IndexIntersection.Count - 1; ++index1)
      {
        InstantValue min = this.Values.FindMin(this.IndexIntersection[index1], this.IndexIntersection[index1 + 1]);
        InstantValue max = this.Values.FindMax(this.IndexIntersection[index1], this.IndexIntersection[index1 + 1]);
        int num1 = this.IndexIntersection[index1];
        int num2 = this.IndexIntersection[index1 + 1];
        double num3 = 0.0;
        double num4 = 0.0;
        
        for (int index2 = num1; index2 < num2; ++index2)
        {
          double num5 = this.InstantAngleRealTimeAvg[index2].Value;
          double num6 = this.Values[index2].Value;
          if (this.Values[index2].Time_ms != 10541.0)
            ;
          double num7 = num6 - num5;
          if (num7 > 0.0)
            num3 += num7;
          else
            num4 += -num7;
        }
        if (num3 >= 30.0 || num4 >= 30.0)
        {
          if (num3 > num4)
          {
            if (valueType == TemporalDataElaborator.ValueType.max)
              this.MinValues.Add(this.Values.FindMin(this.MaxValues.Count <= 0 ? 0 : this.Values.IndexOf(this.MaxValues.Last()), this.Values.IndexOf(max)));
            this.MaxValues.Add(max);
            valueType = TemporalDataElaborator.ValueType.max;
          }
          else
          {
            if (valueType == TemporalDataElaborator.ValueType.min)
              this.MaxValues.Add(this.Values.FindMax(this.Values.IndexOf(this.MinValues.Last()), this.Values.IndexOf(min)));
            this.MinValues.Add(min);
            valueType = TemporalDataElaborator.ValueType.min;
          }
        }
      }
      // Store the global min/max angle of the raw signal for the current sequence.
      this.MaxAngle = this.Values.Count > 0 ? this.Values.ExtraxtValues().Max() : 0.0;
      this.MinAngle = this.Values.Count > 0 ? this.Values.ExtraxtValues().Min() : 0.0;
    }

// minGestureThreshold: minimum gesture amplitude threshold from the GUI.
// Gestures with smaller amplitude are discarded.

    private void RetrieveGesture(float filterThreshold, float minGestureThreshold)
    {
      for (int i = 0; i < this.MaxValues.Count; i++)
      {
        InstantValue instantValue = this.MinValues.Where<InstantValue>((Func<InstantValue, bool>) (x => x.Time_ms < this.MaxValues[i].Time_ms)).LastOrDefault<InstantValue>();
        if (instantValue != null)
        {
          //   duration of the gesture
          double num1 = Math.Abs(this.MaxValues[i].Time_ms - instantValue.Time_ms) / 1000.0;
          //   amplitude of the gesture
          double num2 = Math.Abs(this.MaxValues[i].Value - instantValue.Value);
          //   speed of the gesture
          double num3 = num2 / num1;
          
          // Per-gesture features extracted from the signal.
          // These values can be used later to compute sequence-level statistics.

          SingleGesture singleGesture = new SingleGesture()
          {
            Time_ms = instantValue.Time_ms,
            Start_ms = instantValue.Time_ms,
            End_ms = this.MaxValues[i].Time_ms,
            Amplitude = num2,
            Speed = num3,
            Durata = num1
          };

          // Discard gestures whose amplitude is below the minimum amplitude threshold.
        // Store the valid gesture.
        // The final number of stored gestures corresponds to the action count for the sequence.
          if (num2 >= (double) minGestureThreshold)
            this.ListaGesti.Add(singleGesture);
        }
      }

      // Compute the mean gesture amplitude of the current sequence.
     // This value is used only to remove amplitude outliers.
      double avg_amp = this.ListaGesti.Average<SingleGesture>((Func<SingleGesture, double>) (x => x.Amplitude));
      // Remove gestures whose amplitude is greater than averageAmplitude * filterThreshold.
      // GUI parameter: "Amplitude threshold".
      List<SingleGesture> list = this.ListaGesti.Where<SingleGesture>((Func<SingleGesture, bool>) (x => x.Amplitude > avg_amp * (double) filterThreshold)).ToList<SingleGesture>();
      while (list.Count > 0)
      {
        this.ListaGesti.Remove(list[0]);
        list.RemoveAt(0);
      }
    }

    private enum ValueType
    {
      none,
      min,
      max,
    }
  }
}
