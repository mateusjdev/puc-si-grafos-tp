using System.Diagnostics;

namespace Calculon.Algoritmos
{
    /// <summary>
    /// Coleta tempo, contadores operacionais e alocações durante a execução de algoritmos.
    /// </summary>
    public sealed class MetricasProfiler
    {
        private long _tempoTicks;
        private long _memoriaAlocadaBytes;
        private long _verticesVisitados;
        private long _arestasExploradas;
        private long _relaxamentosBemSucedidos;

        public Medicao IniciarMedicao()
        {
            return new Medicao(this);
        }

        public void RegistrarVerticeVisitado() => Interlocked.Increment(ref _verticesVisitados);

        public void RegistrarArestaExplorada() => Interlocked.Increment(ref _arestasExploradas);

        public void RegistrarRelaxamentoBemSucedido() => Interlocked.Increment(ref _relaxamentosBemSucedidos);

        public MetricasSnapshot ObterMetricas()
        {
            return new MetricasSnapshot(
                TempoExecucaoMs: Math.Round(
                    Interlocked.Read(ref _tempoTicks) * 1000.0 / Stopwatch.Frequency,
                    3),
                VerticesVisitados: Interlocked.Read(ref _verticesVisitados),
                ArestasExploradas: Interlocked.Read(ref _arestasExploradas),
                RelaxamentosBemSucedidos: Interlocked.Read(ref _relaxamentosBemSucedidos),
                MemoriaEstimadaKB: Math.Round(
                    Math.Max(0, Interlocked.Read(ref _memoriaAlocadaBytes)) / 1024.0,
                    2));
        }

        private void RegistrarMedicao(long tempoTicks, long memoriaAlocadaBytes)
        {
            Interlocked.Add(ref _tempoTicks, tempoTicks);
            Interlocked.Add(ref _memoriaAlocadaBytes, memoriaAlocadaBytes);
        }

        public sealed record MetricasSnapshot(
            double TempoExecucaoMs,
            long VerticesVisitados,
            long ArestasExploradas,
            long RelaxamentosBemSucedidos,
            double MemoriaEstimadaKB);

        public sealed class Medicao : IDisposable
        {
            private readonly MetricasProfiler _profiler;
            private readonly Stopwatch _stopwatch;
            private readonly long _memoriaInicial;
            private bool _encerrada;

            internal Medicao(MetricasProfiler profiler)
            {
                _profiler = profiler;
                _stopwatch = new Stopwatch();
                _memoriaInicial = GC.GetAllocatedBytesForCurrentThread();
                _stopwatch.Start();
            }

            public void Dispose()
            {
                if (_encerrada)
                {
                    return;
                }

                _encerrada = true;
                _stopwatch.Stop();
                long memoriaAlocada = GC.GetAllocatedBytesForCurrentThread() - _memoriaInicial;
                _profiler.RegistrarMedicao(_stopwatch.ElapsedTicks, memoriaAlocada);
            }
        }
    }
}
