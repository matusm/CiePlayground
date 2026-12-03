using System;
using System.Globalization;
using System.IO;
using System.Threading;
using At.Matus.BevMetrology;
using At.Matus.StatisticPod;

namespace CiePlayground
{
    class Program
    {
        public static void Main(string[] args)
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("en-US");

            int cctMin = 1900;
            int cctMax = 3900;
            int deltaCct = 100;
            int drawsMonteCarlo = 10_000;

            int numberOfTemperatures = (cctMax - cctMin) / deltaCct;
            int TemperatureForIndex(int i) => cctMin + i * deltaCct;

            string[] filenames = {
                "sE_P15F0T_2026.csv",
                "sE_P30SCT_2026.csv"
            };


            foreach (var filename in filenames)
            {
                // input spectral responsivities for the photometer
                Console.WriteLine($"Filename: {filename}");
                string baseFilename = Path.GetFileNameWithoutExtension(filename);
                SpectralQuantity photometer = SpectralQuantityTools.LoadFromCsv(filename);

                double k = 1000.0; // µA -> nA
                double photCurrent;
                double photQuantity;
                double photoResponsibility;
                double temperature = 2855.5; // K
                SpectralQuantity S;

                photCurrent = BevCie.Integrate(photometer.GetValueFor, BevCie.CieIlluminantA);
                photQuantity = BevCie.K_cd * BevCie.Integrate(BevCie.CieIlluminantA, BevCie.CieV);
                photoResponsibility = k * photCurrent / photQuantity;
                Console.WriteLine($"respo(IlluminantA) = {photoResponsibility:F4} nA/lx");
                photCurrent = BevCie.Integrate(photometer.GetValueFor, BevCie.CieIlluminantL41);
                photQuantity = BevCie.K_cd * BevCie.Integrate(BevCie.CieIlluminantL41, BevCie.CieV);
                photoResponsibility = k * photCurrent / photQuantity;
                Console.WriteLine($"respo(IlluminantL41) = {photoResponsibility:F4} nA/lx");

                var ccfStar = BevCie.CcfStar(photometer.GetValueFor, BevCie.CieIlluminantL41);

                Console.WriteLine($"ccf*(L41) = {ccfStar:F4}");

                //temperature = 2755.5;
                //S = SpectralQuantity.FromPlanck(temperature, 560);
                //photCurrent = BevCie.Integrate(photometer.GetValueFor, S.GetValueFor);
                //photQuantity = BevCie.K_cd * BevCie.Integrate(S.GetValueFor, BevCie.CieV);
                //photoResponsibility = k * photCurrent / photQuantity;
                //Console.WriteLine($"respo({temperature} K) = {photoResponsibility:F4} nA/lx");

                //temperature = 2855.5; // K
                //S = SpectralQuantity.FromPlanck(temperature, 560);
                //photCurrent = BevCie.Integrate(photometer.GetValueFor, S.GetValueFor);
                //photQuantity = BevCie.K_cd * BevCie.Integrate(S.GetValueFor, BevCie.CieV);
                //photoResponsibility = k * photCurrent / photQuantity;
                //Console.WriteLine($"respo({temperature} K) = {photoResponsibility:F4} nA/lx");

                //temperature = 2955.5; // K
                //S = SpectralQuantity.FromPlanck(temperature, 560);
                //photCurrent = BevCie.Integrate(photometer.GetValueFor, S.GetValueFor);
                //photQuantity = BevCie.K_cd * BevCie.Integrate(S.GetValueFor, BevCie.CieV);
                //photoResponsibility = k * photCurrent / photQuantity;
                //Console.WriteLine($"respo({temperature} K) = {photoResponsibility:F4} nA/lx");

                #region Monte Carlo for responsivity
                Console.WriteLine($"Monte Carlo n = {drawsMonteCarlo}");
                photQuantity = BevCie.K_cd * BevCie.Integrate(BevCie.CieIlluminantA, BevCie.CieV); // constant for all draws
                StatisticPod responsivityPod = new StatisticPod();
                bool correlation = true; // correlated uncertainties for all wavelengths
                for (int i = 0; i < drawsMonteCarlo; i++)
                {
                    SpectralQuantity randomizedPhotometer = photometer.Randomize(correlation);
                    photCurrent = BevCie.Integrate(randomizedPhotometer.GetValueFor, BevCie.CieIlluminantA);
                    photoResponsibility = k * photCurrent / photQuantity;
                    responsivityPod.Update(photoResponsibility);
                }
                Console.WriteLine($"respo(IlluminantA)   = {responsivityPod.AverageValue:F4} +/- {responsivityPod.StandardDeviation:F4} nA/lx (correlation={correlation})");
                responsivityPod.Restart(); 
                correlation = false; // uncorrelated uncertainties for all wavelengths
                for (int i = 0; i < drawsMonteCarlo; i++)
                {
                    SpectralQuantity randomizedPhotometer = photometer.Randomize(correlation);
                    photCurrent = BevCie.Integrate(randomizedPhotometer.GetValueFor, BevCie.CieIlluminantA);
                    photoResponsibility = k * photCurrent / photQuantity;
                    responsivityPod.Update(photoResponsibility);
                }
                Console.WriteLine($"respo(IlluminantA)   = {responsivityPod.AverageValue:F4} +/- {responsivityPod.StandardDeviation:F4} nA/lx (correlation={correlation})");

                photQuantity = BevCie.K_cd * BevCie.Integrate(BevCie.CieIlluminantL41, BevCie.CieV); // constant for all draws
                responsivityPod.Restart();
                correlation = true; // correlated uncertainties for all wavelengths
                for (int i = 0; i < drawsMonteCarlo; i++)
                {
                    SpectralQuantity randomizedPhotometer = photometer.Randomize(correlation);
                    photCurrent = BevCie.Integrate(randomizedPhotometer.GetValueFor, BevCie.CieIlluminantL41);
                    photoResponsibility = k * photCurrent / photQuantity;
                    responsivityPod.Update(photoResponsibility);
                }
                Console.WriteLine($"respo(IlluminantL41) = {responsivityPod.AverageValue:F4} +/- {responsivityPod.StandardDeviation:F4} nA/lx (correlation={correlation})");
                responsivityPod.Restart();
                correlation = false; // uncorrelated uncertainties for all wavelengths
                for (int i = 0; i < drawsMonteCarlo; i++)
                {
                    SpectralQuantity randomizedPhotometer = photometer.Randomize(correlation);
                    photCurrent = BevCie.Integrate(randomizedPhotometer.GetValueFor, BevCie.CieIlluminantL41);
                    photoResponsibility = k * photCurrent / photQuantity;
                    responsivityPod.Update(photoResponsibility);
                }
                Console.WriteLine($"respo(IlluminantL41) = {responsivityPod.AverageValue:F4} +/- {responsivityPod.StandardDeviation:F4} nA/lx (correlation={correlation})");








                Console.WriteLine();
                #endregion

                //#region Monte Carlo for ccf*
                //Console.WriteLine($"Monte Carlo start with n = {drawsMonteCarlo}");

                //StatisticPod[] monteCarloArray = new StatisticPod[numberOfTemperatures + 1];
                //for (int i = 0; i <= numberOfTemperatures; i++)
                //{
                //    monteCarloArray[i] = new StatisticPod($"{TemperatureForIndex(i)}"); // this is a hack!
                //}

                //// Monte Carlo draws
                //for (int i = 0; i < drawsMonteCarlo; i++)
                //{
                //    SpectralQuantity randomizedPhotometer = photometer.Randomize(true);
                //    for (int j = 0; j <= numberOfTemperatures; j++)
                //    {
                //        double ccf = BevCie.CcfStar(randomizedPhotometer.GetValueFor, TemperatureForIndex(j));
                //        monteCarloArray[j].Update(ccf);
                //    }
                //}

                //Console.WriteLine("Monte Carlo done");

                //string outFilename = baseFilename + $"_CCF_MC.csv";
                //using (StreamWriter writer = new StreamWriter(outFilename))
                //{
                //    string csvHeader = $"T/K , ccf* , ccf*_avr , ccf*_min , ccf*_max , ccf*_stdev";
                //    writer.WriteLine(csvHeader);
                //    foreach (var dsp in monteCarloArray)
                //    {
                //        int t = int.Parse(dsp.Name);
                //        double ccf0 = BevCie.CcfStar(photometer.GetValueFor, t);
                //        string csvLine = $"{t} , {ccf0:F6} , {dsp.AverageValue:F6} , {dsp.MinimumValue:F6} , {dsp.MaximumValue:F6} , {dsp.StandardDeviation:F6}";
                //        writer.WriteLine(csvLine);
                //    }
                //}
                //Console.WriteLine($"{outFilename} created");

                //outFilename = baseFilename + $"_CCF_4fit.csv";
                //using (StreamWriter writer = new StreamWriter(outFilename))
                //{
                //    string csvHeader = $"T-2856 / K , ccf*-1 , s";
                //    writer.WriteLine(csvHeader);
                //    foreach (var dsp in monteCarloArray)
                //    {
                //        int t = int.Parse(dsp.Name); // second step of the hack
                //        int T1 = t - 2856;
                //        double ccf = BevCie.CcfStar(photometer.GetValueFor, t);
                //        string csvLine = $"{T1,-4} , {ccf - 1,9:F6} , {dsp.StandardDeviation:F6}";
                //        writer.WriteLine(csvLine);
                //    }
                //}

                //Console.WriteLine($"{outFilename} created");
                //Console.WriteLine();
                //#endregion

            }
        }
    }
}


