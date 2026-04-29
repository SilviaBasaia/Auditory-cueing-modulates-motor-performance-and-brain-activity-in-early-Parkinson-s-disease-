using Newtonsoft.Json;
using OxyPlot;
using OxyPlot.Annotations;
using OxyPlot.Axes;
using OxyPlot.Series;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using SmartXLS;
using Microsoft.Win32;
using System.Diagnostics;
using System.Threading;
using System.Windows.Markup;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Rebar;
using System.Reflection;

namespace Visualizzatore_Guanto_San_Raffaele
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        //private List<DataChunkExtended> chunksExtendedList;
        //private List<DataChunk> chunksList;     // lista di chunk di dati in cui il paziente dovrebbe muovere la mano

        private List<int> MovementActivityIdx;                     // lista di indici che di chunk attivi nella lista allActivityChunked
        private List<BothHandsActivityDataChunk> allActivityChunked;       // in ogni chunk ci sono i dati sia della dx che della sx e comprende un'attivita'

        private BothHandsChunk globalDataExtended;   // the full data
        private Config config = null;

        private TemporalDataElaborator fullDataExaminedSx;
        private TemporalDataElaborator fullDataExaminedDx;

        private double minDeg = 0, maxDeg = 180;    // gradi minimi e massimi di apertura della mano stimati

        private Uri path = default;

        private List<InstantValueList> valuesListDX;        // Valori grezzi 
        private List<InstantValueList> valuesListSX;        // Valori grezzi

        private int thresholdDegree = 10;

        private int currentChunkIndex = 0;  // Sequenza che sto visualizzando

        public MainWindow()
        {
            InitializeComponent();

            CultureInfo customCulture = new CultureInfo("en-US");
            CultureInfo.CurrentCulture = customCulture;
        }

        /// <summary>
        /// Esegue tutta l'analisi e salva i file
        /// </summary>
        private void Button_Analyze_Click(object sender, RoutedEventArgs e)
        {
            if (valuesListDX != null)
            {
                Analyze();
                SwitchView(true);
            }
            else
            {
                lblMessage.Content = "Caricare il file prima di tutto";
            }
        }

        /// <summary>
        /// Plot the next section if available
        /// </summary>
        private void Button_Next_Click(object sender, RoutedEventArgs e)
        {
            if (allActivityChunked != null && currentChunkIndex < allActivityChunked.Count - 1)
            {
                currentChunkIndex++;
                currentHand = allActivityChunked[currentChunkIndex].HandMoving;
                Plot();
            }
            lblSeqNumber.Content = currentChunkIndex;
        }

        /// <summary>
        /// Plot the previous section if available
        /// </summary>
        private void Button_Prev_Click(object sender, RoutedEventArgs e)
        {
            if (allActivityChunked != null && currentChunkIndex > 0)
            {
                currentChunkIndex--;
                currentHand = allActivityChunked[currentChunkIndex].HandMoving;
                Plot();
            }
            lblSeqNumber.Content = currentChunkIndex;
        }

        /// <summary>
        /// Siccome i task c e d sono complessi da essere analizati perche' hanno numerosi tempi morti ho fatto un analizzatore ad hoc che pero non funziona se cambio il config file
        /// </summary>
        private void Analyze()
        {
            currentChunkIndex = 0;

            // check se i valori di gradi minimi e massimi vanno bene
            try
            {
                minDeg = double.Parse(minDegField.Text);
                maxDeg = double.Parse(maxDegField.Text);

                List<InstantValue> resultInstantDegreeDX = RawValueAnalyzer.FromRawValuesToDegree(valuesListDX, minDeg, maxDeg);
                List<InstantValue> resultInstantDegreeSX = RawValueAnalyzer.FromRawValuesToDegree(valuesListSX, minDeg, maxDeg);

                fullDataExaminedDx = new TemporalDataElaborator(config, resultInstantDegreeDX, float.Parse(mainFreqDivider.Text), float.Parse(filterThreshold.Text, NumberStyles.AllowDecimalPoint), float.Parse(minGestureThreshold.Text, NumberStyles.AllowDecimalPoint));
                fullDataExaminedSx = new TemporalDataElaborator(config, resultInstantDegreeSX, float.Parse(mainFreqDivider.Text), float.Parse(filterThreshold.Text, NumberStyles.AllowDecimalPoint), float.Parse(minGestureThreshold.Text, NumberStyles.AllowDecimalPoint));

                globalDataExtended.RightHand = new DataChunkExtended(fullDataExaminedDx, config, Hand.Right);
                globalDataExtended.LeftHand = new DataChunkExtended(fullDataExaminedSx, config, Hand.Left);

                pnlResult.Visibility = Visibility.Visible;

                allActivityChunked = Tools.NewBothHandsChunker(config, globalDataExtended);

                lblTrLen.Content = allActivityChunked[0].LeftHand.TrDuration_ms;
            }
            catch (Exception ex)
            {
                lblMessage.Content = "Gradi devono andare da 0.00 a 200.00 usare punto come separatore";
            }

            // Salva vari file csv con i grafici
            //    SaveResult();
        }

        private void Plot()
        {
            switch (selectedView)
            {
                case ViewType.Full:

                    switch (currentHand)
                    {
                        case Hand.Left:
                            PlotChunk(globalDataExtended.LeftHand, debugBox.IsChecked == true);
                            lblHandType.Content = Hand.Left;
                            lblTimeMS.Content = Decimal.Round((decimal)(globalDataExtended.LeftHand.ValuesDeg.Last().Time_ms / 1000.0), 3);
                            lblGestiNumero.Content = globalDataExtended.LeftHand.GesturesList.Count();
                            break;
                        case Hand.Right:
                            PlotChunk(globalDataExtended.RightHand, debugBox.IsChecked == true);
                            lblHandType.Content = Hand.Right;
                            lblTimeMS.Content = Decimal.Round((decimal)(globalDataExtended.RightHand.ValuesDeg.Last().Time_ms / 1000.0), 3);
                            lblGestiNumero.Content = globalDataExtended.RightHand.GesturesList.Count();
                            break;
                    }

                    break;
                case ViewType.Sequence:
                    switch (currentHand)
                    {
                        case Hand.Left:
                            PlotChunk(allActivityChunked[currentChunkIndex].LeftHand, debugBox.IsChecked == true);
                            UpdateInfoWindow(ViewType.Sequence, allActivityChunked[currentChunkIndex].LeftHand);
                            lblMano.Content = Hand.Left;
                            break;
                        case Hand.Right:
                            PlotChunk(allActivityChunked[currentChunkIndex].RightHand, debugBox.IsChecked == true);
                            UpdateInfoWindow(ViewType.Sequence, allActivityChunked[currentChunkIndex].RightHand);
                            lblMano.Content = Hand.Right;
                            break;
                    }

                    //PlotChunk(allActivityChunked[currentChunkIndex], debugBox.IsChecked == true);
                    break;
            }
        }

        //private void PlotChunk(BothHandsActivityDataChunk chunk, bool debug = false)
        //{
        //    switch (chunk.HandMoving)
        //    {
        //        case Hand.Left:
        //            PlotChunk(chunk.LeftHand, debug);
        //            UpdateInfoWindow(ViewType.Sequence, chunk.LeftHand);
        //            break;
        //        case Hand.Right:
        //            PlotChunk(chunk.RightHand, debug);
        //            UpdateInfoWindow(ViewType.Sequence, chunk.RightHand);
        //            break;
        //    }
        //}

        private void UpdateInfoWindow(ViewType view, ActivityDataChunk data)
        {
            switch (view)
            {
                case ViewType.Full:
                    break;
                case ViewType.Sequence:
                    lblSeqNumber.Content = currentChunkIndex;
                    //lblMano.Content = data.HandType;
                    lblTrLen.Content = data.TrDuration_ms;
                    lblTrLen2.Content = data.TrDuration_ms;
                    lblTRNumber.Content = data.NumberOfTR;
                    lblDurationms.Content = data.Duration_ms;
                    lblActivityType.Content = data.activityType;
                    lblCueEnabled.Content = data.CueEnabled;
                    lblDemultiplierEnabled.Content = data.Demultiplier;
                    lblMismatchLightEnabled.Content = data.MismatchLight;
                    lblNumeroGesti.Content = data.GesturesList.Count;

                    if (data.GesturesList.Count > 0)
                    {
                        lblAngoloMax.Content = Decimal.Round((decimal)data.ValuesDeg.FindMax().Value, 2) + " deg";
                        lblAngoloMin.Content = Decimal.Round((decimal)data.ValuesDeg.FindMin().Value, 2) + " deg";
                        lblAvgAmpiezza.Content = Decimal.Round((decimal)data.AmplitudeAvg, 2) + " deg";
                        lblAvgSpeed.Content = Decimal.Round((decimal)data.SpeedAvg, 2) + " deg/s";
                    }
                    else
                    {
                        lblAngoloMax.Content = "x";
                        lblAngoloMin.Content = "x";
                        lblAvgAmpiezza.Content = "x";
                        lblAvgSpeed.Content = "x";
                    }

                    //lblHandVisibility.Content = data.DisplayHands;
                    break;
            }
        }

        private void PlotChunk(DataChunkExtended chunk, bool debug = false)
        {
            if (plotSpace.Model != null)
            {
                plotSpace.Model.ResetAllAxes();
                plotSpace.Model = null;
            }

            PlotModel plt = new PlotModel { Title = "Angoli andamento temporale" };

            plt.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, AxisTitleDistance = 20, Title = "time [ms]", TitleFontSize = 15 });
            plt.Axes.Add(new LinearAxis { Position = AxisPosition.Left, AxisTitleDistance = 20, Minimum = minDeg, Maximum = maxDeg, Title = "Angolo chiusura", TitleFontSize = 15 });

            //Plotting ampliezza nel tempo
            var lineSeries = new LineSeries { };
            foreach (InstantValue i in chunk.ValuesDeg)
            {
                lineSeries.Points.Add(new DataPoint(i.Time_ms, i.Value));
            }
            plt.Series.Add(lineSeries);

            double X = chunk.TrDuration_ms;
            if (chunk.NumberOfTR > 0)
            {
                for (int i = 0; i < chunk.IdxOfTr.Count; i++)
                {
                    LineAnnotation Line = new LineAnnotation()
                    {
                        StrokeThickness = 2,
                        LineStyle = LineStyle.Solid,
                        Color = OxyColors.Red,
                        Type = LineAnnotationType.Vertical,
                        Text = "TR",
                        TextColor = OxyColors.Red,
                        X = chunk.ValuesDeg.Count > 0 ?  chunk.ValuesDeg[chunk.IdxOfTr[i]].Time_ms : 0,
                    };
                    plt.Annotations.Add(Line);
                }
            }

            if (debug)              // STAMPO LA MEDIA IN TEMPO REALE
            {
                var s1 = new ScatterSeries { MarkerType = MarkerType.Circle };
                foreach (InstantValue i in chunk.InstantAngleRealTimeAvg)
                {
                    s1.Points.Add(new ScatterPoint(i.Time_ms, i.Value, 1, 15));
                }
                plt.Series.Add(s1);
            }

            if (debug && false)              // STAMPO I TAGLI VERTICALI DOVE VENGONO SEZIONATE LE SEZIONI
            {
                foreach (int i in chunk.IndexIntersection)
                {
                    LineAnnotation Line = new LineAnnotation()
                    {
                        StrokeThickness = 2,
                        LineStyle = LineStyle.Solid,
                        Color = OxyColors.Black,
                        Type = LineAnnotationType.Vertical,
                        Text = "Split",
                        TextColor = OxyColors.Red,
                        X = chunk.ValuesDeg[i].Time_ms,
                    };
                    plt.Annotations.Add(Line);
                }
            }

            if (debug) // stampo i min e max
            {
                var scatterMax = new ScatterSeries { MarkerType = MarkerType.Triangle };
                foreach (InstantValue m in chunk.MaxValues)
                {
                    scatterMax.Points.Add(new ScatterPoint(m.Time_ms, m.Value, 7, 20));
                }
                plt.Series.Add(scatterMax);

                var scatterMin = new ScatterSeries { MarkerType = MarkerType.Triangle };
                foreach (InstantValue m in chunk.MinValues)
                {
                    scatterMin.Points.Add(new ScatterPoint(m.Time_ms, m.Value, 7, 20));
                }
                plt.Series.Add(scatterMin);
            }


            plotSpace.Model = plt;

            // Disegno il secondo plot
            var plt2 = new PlotModel { Title = "Velocita'" };
            var plt3 = new PlotModel { Title = "Ampiezza" };

            if (chunk.ValuesDeg.Count > 0)
            {
                // Disegno il secondo plot
                plt2.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, AxisTitleDistance = 20, Minimum = chunk.ValuesDeg[0].Time_ms, Maximum = chunk.ValuesDeg[chunk.ValuesDeg.Count - 1].Time_ms, Title = "time [ms]", TitleFontSize = 15 });
                plt2.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Speed", TitleFontSize = 15, Minimum = 0, Maximum = 1500 });

                var scatterSpeed = new ScatterSeries { MarkerType = MarkerType.Triangle };
                var SpeedLine = new LineSeries { };
                SpeedLine.Title = "Velocita'";
                foreach (SingleGesture g in chunk.GesturesList)
                {
                    if (g.Amplitude > thresholdDegree)
                    {
                        scatterSpeed.Points.Add(new ScatterPoint(g.Time_ms, g.Speed, 3));
                        SpeedLine.Points.Add(new DataPoint(g.Time_ms, g.Speed));
                    }
                }
                plt2.Series.Add(scatterSpeed);
                plt2.Series.Add(SpeedLine);

                plotSpeed.Model = plt2;

                // Disegno il terzo plot
                plt3.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, AxisTitleDistance = 20, Minimum = chunk.ValuesDeg[0].Time_ms, Maximum = chunk.ValuesDeg[chunk.ValuesDeg.Count - 1].Time_ms, Title = "time [ms]", TitleFontSize = 15 });
                plt3.Axes.Add(new LinearAxis { Position = AxisPosition.Left, AxisTitleDistance = 20, Title = "Ampiezza", TitleFontSize = 15, Minimum = 0, Maximum = 190 });

                var scatterAmpiezza = new ScatterSeries { MarkerType = MarkerType.Circle };
                var AmpiezzaLine = new LineSeries { };
                AmpiezzaLine.Title = "Ampiezza";
                foreach (SingleGesture g in chunk.GesturesList)
                {
                    if (g.Amplitude > thresholdDegree)
                    {
                        scatterAmpiezza.Points.Add(new ScatterPoint(g.Time_ms, g.Amplitude, 3));
                        AmpiezzaLine.Points.Add(new DataPoint(g.Time_ms, g.Amplitude));
                    }
                }
                plt3.Series.Add(scatterAmpiezza);
                plt3.Series.Add(AmpiezzaLine);

                plotAmpiezza.Model = plt3;
            }

            if (false)
            {
                //using (var stream = File.Create((new Uri(FileManager.PlotDirectoryPath + "/plotAngle_" + chunk.SequenceNumber + ".pdf")).AbsolutePath))
                //{
                //    var pdfExporter = new PdfExporter { Width = 600, Height = 400 };
                //    pdfExporter.Export(plt, stream);
                //}

                //using (var stream = File.Create((new Uri(FileManager.PlotDirectoryPath + "/plotSpeed_" + chunk.SequenceNumber + ".pdf")).AbsolutePath))
                //{
                //    var pdfExporter = new PdfExporter { Width = 600, Height = 400 };
                //    pdfExporter.Export(plt2, stream);
                //}

                //using (var stream = File.Create((new Uri(FileManager.PlotDirectoryPath + "/plotAmpiezza_" + chunk.SequenceNumber + ".pdf")).AbsolutePath))
                //{
                //    var pdfExporter = new PdfExporter { Width = 600, Height = 400 };
                //    pdfExporter.Export(plt3, stream);
                //}
            }
        }

        private ViewType selectedView = ViewType.Full;
        private Hand currentHand;

        private void Button_Switch_View(object sender, RoutedEventArgs e)
        {
            SwitchView();
        }

        private void SwitchView(bool setViewFull = false)
        {
            if (setViewFull)
            {
                selectedView = ViewType.Full;
            }
            else
            {
                selectedView = selectedView == ViewType.Full ? ViewType.Sequence : ViewType.Full;
            }

            pnlFullView.Visibility = selectedView == ViewType.Full ? Visibility.Visible : Visibility.Collapsed;
            pnlSequenceView.Visibility = selectedView != ViewType.Full ? Visibility.Visible : Visibility.Collapsed;

            plotSpeed.Visibility = selectedView != ViewType.Full ? Visibility.Visible : Visibility.Collapsed;
            plotAmpiezza.Visibility = selectedView != ViewType.Full ? Visibility.Visible : Visibility.Collapsed;

            if (selectedView == ViewType.Full)
            {
                Grid.SetRowSpan(plotPanel, 3);
            }
            else
            {
                Grid.SetRowSpan(plotPanel, 1);
            }

            Plot();
        }


        private enum ViewType
        {
            Full,
            Sequence
        }

        private void Button_SwitchHand(object sender, RoutedEventArgs e)
        {
            switch (currentHand)
            {
                case Hand.Left:
                    currentHand = Hand.Right;
                    break;
                case Hand.Right:
                    currentHand = Hand.Left;
                    break;
            }

            Plot();
        }


        /// <summary>
        /// Se e' un esercizio con solo una mano allora carico i dati solo della mano corretta, altrimenti carico i dati di entrambe le mani
        /// Per controllare uso la dimensione dei file.
        /// Dovrei controllare se usando entrambi i guanti lui salva i dati su entrambi sempre
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void OpenFile(object sender, RoutedEventArgs e)
        {
            minDeg = 0;
            maxDeg = 180;
            currentChunkIndex = 0;
            try
            {
                FileManager.LoadResult(Properties.Settings.Default.InitialPath);

                Properties.Settings.Default.InitialPath = FileManager.DataFolderPath;
                Properties.Settings.Default.Save();

                config = JsonConvert.DeserializeObject<Config>(File.ReadAllText(FileManager.ConfigFilePath.AbsolutePath));

                FileInfo infoLeft = new FileInfo(FileManager.LeftHandFileName.AbsolutePath);
                FileInfo infoRight = new FileInfo(FileManager.RightHandFileName.AbsolutePath);

                lblMessage.Content = "Dati caricati con successo!  Task: " + config._task;
                valuesListDX = RawValueAnalyzer.ManageRawData(FileManager.RightHandFileName);
                valuesListSX = RawValueAnalyzer.ManageRawData(FileManager.LeftHandFileName);
            }
            catch (FileNotFoundException ex)
            {
                lblMessage.Content = "File Not Found! " + ex.Message;
            }
        }

        private List<int> TASK_C_D_RIGHT = new List<int>() { 2, 10, 18, 26, 34, 42 };
        private List<int> TASK_C_D_LEFT = new List<int>() { 6, 14, 22, 30, 38, 46 };

        private List<int> TASK_B_CONGRUENTE = new List<int>() { 1, 21, 36, 46, 71 };
        private List<int> TASK_B_DEMOLTIPLICATO = new List<int>() { 6, 26, 31, 56, 66 };
        private List<int> TASK_B_MISMATCH = new List<int>() { 11, 16, 41, 51, 61 };


        class TREND
        {
            public TREND(string reference, List<int> tasks)
            {
                Amplitudes = new List<double>();
                Speeds = new List<double>();
                CountGesti = new List<int>();
                Reference = reference;
                Tasks = tasks;
            }
            public string Reference { get; set; }
            public List<double> Amplitudes { get; set; }
            public List<double> Speeds { get; set; }

            public List<int> Tasks { get; set; }
            public List<int> CountGesti { get; internal set; }
        }

        private void ExportData(WorkBook excel, ref int row, List<int> tasks, string reference, Hand hand, out TREND trend)
        {
            trend = new TREND(reference, tasks);
            foreach (var index in tasks)
            {
                if (index < allActivityChunked.Count)
                {
                    var item = allActivityChunked[index];
                    ActivityDataChunk data = null;
                    switch (hand)
                    {
                        case Hand.Left:
                            data = item.LeftHand;
                            break;
                        case Hand.Right:
                            data = item.RightHand;
                            break;
                        default:
                            break;
                    }

                    var amplitudes = data.GesturesList.Select(x => x.Amplitude);
                    var speeds = data.GesturesList.Select(x => x.Speed);
                    var times = data.GesturesList.Select(x => x.Time_ms);
                    ListExtensions.LinearRegression(times.ToArray(), amplitudes.ToArray(), out double amp_squared, out double amp_intercept, out double amp_slope);
                    ListExtensions.LinearRegression(times.ToArray(), speeds.ToArray(), out double speed_squared, out double speed_intercept, out double speed_slope);

                    excel.setNumber(row, 0, index);
                    excel.setNumber(row, 1, data.GesturesList.Count);
                    excel.setText(row, 2, reference);
                    excel.setNumber(row, 3, data.AmplitudeAvg);
                    excel.setNumber(row, 4, amplitudes.StdDev());
                    excel.setNumber(row, 5, amp_slope);

                    excel.setNumber(row, 6, data.SpeedAvg);
                    excel.setNumber(row, 7, speeds.StdDev());
                    excel.setNumber(row, 8, speed_slope);

                    trend.Amplitudes.Add(amp_slope);
                    trend.Speeds.Add(speed_slope);
                    trend.CountGesti.Add(data.GesturesList.Count);


                    row++;
                }
                else
                {

                }




            }

        }
        private void ExportStatistics(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Filter = "Excel (*.xlsx)|*.xlsx";
            dlg.OverwritePrompt = true;
            if (dlg.ShowDialog().Value)
            {
                WorkBook excel = new WorkBook();

                excel.setText(0, 0, FileManager.DataName);
                excel.setText(1, 0, "STATISTICHE INTRA SEQUENZA");
                excel.setText(2, 0, "#SEQ");
                excel.setText(2, 1, "#ACTION");
                excel.setText(2, 2, "REFERENCE");
                excel.setText(2, 3, "AVG AMPL. [deg]");
                excel.setText(2, 4, "STD AMPL. [deg]");
                excel.setText(2, 5, "AMPL. TREND");
                excel.setText(2, 6, "AVG SPEED  [deg/s]");
                excel.setText(2, 7, "STD SPEED  [deg/s]");
                excel.setText(2, 8, "SPEED TREND");

                int row = 4;




                var task_type = config._task;
                List<TREND> trends = new List<TREND>();

                switch (task_type)
                {
                    case Tasks.None:
                        break;
                    case Tasks.Task_A:
                        break;
                    case Tasks.Task_D:
                    case Tasks.Task_C:
                        ExportData(excel, ref row, TASK_C_D_RIGHT, "RIGHT", Hand.Right, out TREND trend_right);
                        ExportData(excel, ref row, TASK_C_D_LEFT, "LEFT", Hand.Left, out TREND trend_left);
                        trends.Add(trend_right);
                        trends.Add(trend_left);
                        break;
                    case Tasks.Task_B:
                        ExportData(excel, ref row, TASK_B_CONGRUENTE, "CONGRUENTE", Hand.Right, out TREND trend_congruente);
                        ExportData(excel, ref row, TASK_B_DEMOLTIPLICATO, "DEMOLTIPLICATO", Hand.Right, out TREND trend_demoltiplicato);
                        ExportData(excel, ref row, TASK_B_MISMATCH, "MISMATCH", Hand.Right, out TREND trend_mismatch);
                        trends.Add(trend_congruente);
                        trends.Add(trend_demoltiplicato);
                        trends.Add(trend_mismatch);
                        break;
                    default:
                        break;
                }



                row++;
                row++;


                {
                    excel.setText(row++, 0, "STATISTICHE SEQUENZE");
                    excel.setText(row, 0, "REFERENCE");
                    excel.setText(row, 0, "AVG COUNT");
                    excel.setText(row, 2, "AVG AMPL.");
                    excel.setText(row, 3, "STD AMPL.");
                    excel.setText(row, 4, "AVG TREND AMPL.");
                    excel.setText(row, 5, "AVG SPEED");
                    excel.setText(row, 6, "STD SPEED");
                    excel.setText(row, 7, "AVG TREND SPEED");
                    row++;

                    foreach (var trend in trends)
                    {
                        var chunks = allActivityChunked.Where((x, index) => trend.Tasks.Contains(index)).Select(x =>
                        {
                            if (task_type == Tasks.Task_B)
                            {
                                return x.RightHand;
                            }
                            else
                            {
                                switch (x.HandMoving)
                                {
                                    case Hand.Left:
                                        return x.LeftHand;
                                    case Hand.Right:
                                        return x.RightHand;
                                    default:
                                        return null;
                                }
                            }
                           
                        }).ToList();


                        var avg_amplitude = chunks.Average(x => x.AmplitudeAvg);
                        var std_amplitude = chunks.Select(x => x.AmplitudeAvg).StdDev();
                        var trend_amplitude = trend.Amplitudes.Average();

                        var avg_speed = chunks.Average(x => x.SpeedAvg);
                        var std_speed = chunks.Select(x => x.SpeedAvg).StdDev();
                        var trend_speed = trend.Speeds.Average();

                        excel.setText(row, 0, $"{trend.Reference}");
                        excel.setNumber(row, 1, trend.CountGesti.Average());
                        excel.setNumber(row, 2, avg_amplitude);
                        excel.setNumber(row, 3, std_amplitude);
                        excel.setNumber(row, 4, trend_amplitude);
                        excel.setNumber(row, 5, avg_speed);
                        excel.setNumber(row, 6, std_speed);
                        excel.setNumber(row, 7, trend_speed);
                        row++;
                    }


                    row++;

                }




                try
                {
                    excel.writeXLSX(dlg.FileName);
                    Process.Start(dlg.FileName);
                }
                catch (Exception ex)
                {

                }

            }


        }

        /// <summary>
        /// Plot all images and produces all the csv result file.
        /// </summary>
        private void SaveResult()
        {
            StringBuilder sSx = new StringBuilder();
            sSx.Append("sep=;\n");
            foreach (InstantValue v in fullDataExaminedSx.Values)
            {
                sSx.AppendFormat("{0}; {1}; {2:F2}\n", v.Time_ms, v.Trigger, v.Value);
            }
            FileManager.SaveFile(path, "InstantAngleValueSx.csv", sSx.ToString());

            StringBuilder sDx = new StringBuilder();
            sDx.Append("sep=;\n");
            foreach (InstantValue v in fullDataExaminedDx.Values)
            {
                sDx.AppendFormat("{0}; {1}; {2:F2}\n", v.Time_ms, v.Trigger, v.Value);
            }
            FileManager.SaveFile(path, "InstantAngleValueDx.csv", sDx.ToString());

            //// file di test per vedere se faccio i chunk bene
            //StringBuilder s1 = new StringBuilder();
            //s1.Append("sep=;\n");
            //foreach (DataChunk chunk in chunksList)
            //{
            //    s1.AppendFormat("New Chunk Tr: {0}; Seq number: {1};  cue enabled: {2}; cue ms: {3}; demultiplire: {4}; dem val: {5}; lightmismatch: {6}; heavy mismsatch: {7}\n", chunk.TrDuration_ms, chunk.SequenceNumber, chunk.CueEnabled, chunk.Cue_ms, chunk.Demultiplier, chunk.DemultiValue, chunk.MismatchLight, chunk.MismatchLight);

            //    foreach (InstantValue val in chunk.ValuesDeg)
            //    {
            //        s1.AppendFormat("{0}; {1:F2}\n", val.Time_ms, val.Value);
            //    }
            //}
            //FileManager.SaveFile(path, "chunks.csv", s1.ToString());

            //double avgAngleMax = 0.001, avgAngleMin = 0.001, avgAmplitude = 0.001, avgSpeed = 0.001, avgNumber = 0.001;
            //double avgAngleMaxDx = 0.001, avgAngleMinDx = 0.001, avgAmplitudeDx = 0.001, avgSpeedDx = 0.001, avgNumberDx = 0.001;
            //double avgAngleMaxSx = 0.001, avgAngleMinSx = 0.001, avgAmplitudeSx = 0.001, avgSpeedSx = 0.001, avgNumberSx = 0.001;
            //int sxGesture = 0, dxGesture = 0;

            //var s2 = new StringBuilder();
            //s2.Append("sep=;\n");
            //s2.Append("Task type: " + config._task + "\n");
            //s2.Append("Task note: " + config._Note + "\n");
            //s2.Append("Numero di segmenti in movimento: " + chunksExtendedList.Count + "\n");

            //s2.Append("Value for each chunk\n\n");
            //s2.Append("sequenza; mano; angolo Max; angolo min; avg ampiezza; avg speed; numero gesti corretti" + "\n");
            //foreach (DataChunkExtended chunk in chunksExtendedList)
            //{
            //    s2.AppendFormat("{0}; {1}; {2:F2}; {3:F2}; {4:F2}; {5:F2}; {6:F2}\n", chunk.SequenceNumber, chunk.HandType, chunk.AngleMax, chunk.AngleMin, chunk.AmplitudeAvg, chunk.SpeedAvg, chunk.NumberOfCorrectGesture);

            //    avgAngleMax += chunk.AngleMax;
            //    avgAngleMin += chunk.AngleMin;
            //    avgAmplitude += chunk.AmplitudeAvg;
            //    avgSpeed += chunk.SpeedAvg;
            //    avgNumber += chunk.NumberOfCorrectGesture;

            //    switch (chunk.HandType)
            //    {
            //        case Hand.Right:
            //            dxGesture++;
            //            avgAngleMaxDx += chunk.AngleMax;
            //            avgAngleMinDx += chunk.AngleMin;
            //            avgAmplitudeDx += chunk.AmplitudeAvg;
            //            avgSpeedDx += chunk.SpeedAvg;
            //            avgNumberDx += chunk.NumberOfCorrectGesture;
            //            break;

            //        case Hand.Left:
            //            sxGesture++;
            //            avgAngleMaxSx += chunk.AngleMax;
            //            avgAngleMinSx += chunk.AngleMin;
            //            avgAmplitudeSx += chunk.AmplitudeAvg;
            //            avgSpeedSx += chunk.SpeedAvg;
            //            avgNumberSx += chunk.NumberOfCorrectGesture;
            //            break;
            //    }
            //}

            //s2.AppendFormat("\n{0}; ; {1:F2}; {2:F2}; {3:F2}; {4:F2}; {5:F2}\n", "AVG Mano Destra", avgAngleMaxDx / dxGesture, avgAngleMinDx / dxGesture, avgAmplitudeDx / dxGesture, avgSpeedDx / dxGesture, avgNumberDx / dxGesture);
            //s2.AppendFormat("\n{0}; ; {1:F2}; {2:F2}; {3:F2}; {4:F2}; {5:F2}\n", "AVG Mano Sinistra", avgAngleMaxSx / sxGesture, avgAngleMinSx / sxGesture, avgAmplitudeSx / sxGesture, avgSpeedSx / sxGesture, avgNumberSx / sxGesture);
            //s2.AppendFormat("\n{0}; ; {1:F2}; {2:F2}; {3:F2}; {4:F2}; {5:F2}\n", "AVG Global", avgAngleMax / chunksExtendedList.Count, avgAngleMin / chunksExtendedList.Count, avgAmplitude / chunksExtendedList.Count, avgSpeed / chunksExtendedList.Count, avgNumber / chunksExtendedList.Count);

            //FileManager.SaveFile(path, "result.csv", s2.ToString());
        }
    }
}