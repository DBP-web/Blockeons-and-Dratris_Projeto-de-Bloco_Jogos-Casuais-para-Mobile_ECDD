using System;

namespace BlockeonsDratris.Core
{
    /// <summary>
    /// Vigor (fichas de batalha). Máximo 5. Recarga natural total em 1 hora
    /// (12 min por ponto), calculada pelo horário salvo, então continua com o app fechado.
    /// </summary>
    public static class VigorSystem
    {
        public const int MaxVigor = 5;
        public const int SecondsPerPoint = 720; // 5 x 720 s = 3600 s = 1 hora

        /// <summary>Disparado sempre que o vigor muda (consumo, recarga, poção, anúncio).</summary>
        public static event Action OnVigorChanged;

        public static int Current
        {
            get { Refresh(); return SaveSystem.Data.vigor; }
        }

        public static bool IsFull => Current >= MaxVigor;
        public static bool HasVigor => Current > 0;

        /// <summary>Segundos restantes para o próximo ponto. 0 se a barra estiver cheia.</summary>
        public static int SecondsToNextPoint
        {
            get
            {
                Refresh();
                var d = SaveSystem.Data;
                if (d.vigor >= MaxVigor) return 0;

                long elapsed = (DateTime.UtcNow.Ticks - d.lastVigorTimestamp) / TimeSpan.TicksPerSecond;
                return (int)Math.Max(0, SecondsPerPoint - elapsed);
            }
        }

        /// <summary>Aplica a recarga natural acumulada desde o último ponto contado.</summary>
        public static void Refresh()
        {
            var d = SaveSystem.Data;
            long now = DateTime.UtcNow.Ticks;

            // Primeiro uso (ou save antigo): inicializa o relógio
            if (d.lastVigorTimestamp == 0)
            {
                d.lastVigorTimestamp = now;
                return;
            }

            // Barra cheia não acumula tempo
            if (d.vigor >= MaxVigor)
            {
                d.lastVigorTimestamp = now;
                return;
            }

            long elapsedSec = (now - d.lastVigorTimestamp) / TimeSpan.TicksPerSecond;

            // Relógio do aparelho voltou no tempo: reinicia a referência
            if (elapsedSec < 0)
            {
                d.lastVigorTimestamp = now;
                return;
            }

            int gained = (int)(elapsedSec / SecondsPerPoint);
            if (gained <= 0) return;

            d.vigor = Math.Min(MaxVigor, d.vigor + gained);

            if (d.vigor >= MaxVigor)
                d.lastVigorTimestamp = now;
            else
                // Preserva o "resto" de tempo já decorrido
                d.lastVigorTimestamp += (long)gained * SecondsPerPoint * TimeSpan.TicksPerSecond;

            SaveSystem.Save();
            OnVigorChanged?.Invoke();
        }

        /// <summary>Gasta 1 ponto de vigor. Retorna false se não houver.</summary>
        public static bool TryConsume()
        {
            Refresh();
            var d = SaveSystem.Data;
            if (d.vigor <= 0) return false;

            // Se estava cheio, a contagem da recarga começa agora
            if (d.vigor >= MaxVigor)
                d.lastVigorTimestamp = DateTime.UtcNow.Ticks;

            d.vigor--;
            SaveSystem.Save();
            OnVigorChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Adiciona vigor (poção ou anúncio). Retorna false se a barra já está cheia,
        /// evitando desperdício de poção e abuso do vídeo recompensado.
        /// </summary>
        public static bool TryAdd(int amount = 1)
        {
            Refresh();
            var d = SaveSystem.Data;
            if (amount <= 0 || d.vigor >= MaxVigor) return false;

            d.vigor = Math.Min(MaxVigor, d.vigor + amount);

            // Ao encher, a contagem para; senão o relógio segue como estava
            if (d.vigor >= MaxVigor)
                d.lastVigorTimestamp = DateTime.UtcNow.Ticks;

            SaveSystem.Save();
            OnVigorChanged?.Invoke();
            return true;
        }
    }
}