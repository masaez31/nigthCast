using System.Collections.Generic;
using NightCast.Core;

namespace NightCast.Runtime.Fishing
{
    public sealed class SonarMark
    {
        public int Id;
        public float WorldX;
        public float Depth;
        public bool IsBoss;
    }

    /// <summary>
    /// Logica pura de simulacion de la sonda de Alta Mar (Nivel 4), desacoplada de RectTransform/UI.
    /// </summary>
    public sealed class SonarController
    {
        private readonly List<SonarMark> _marks = new List<SonarMark>(FishingBalanceConfig.SonarMaxMarks);
        private int _nextMarkId = 1;
        private float _sweepAngle;
        private float _pingTimer;
        private float _spawnTimer;

        public IReadOnlyList<SonarMark> Marks => _marks;
        public float SweepAngle => _sweepAngle;

        public void ResetForSession()
        {
            _marks.Clear();
            _nextMarkId = 1;
            _sweepAngle = 0f;
            _pingTimer = 0f;
            _spawnTimer = 2.8f;

            AddMark(-220f, 0.42f, false);
            AddMark(190f, 0.60f, false);
            AddMark(410f, 0.76f, true);
        }

        public void Clear()
        {
            _marks.Clear();
        }

        public void Tick(float dt, float kayakX, bool allowPing, IRandomProvider rng, out bool shouldEmitPing)
        {
            shouldEmitPing = false;
            _sweepAngle = (_sweepAngle - dt * FishingBalanceConfig.SonarSweepDegreesPerSec) % 360f;

            _pingTimer -= dt;
            if (_pingTimer <= 0f)
            {
                _pingTimer = FishingBalanceConfig.SonarPingInterval;
                shouldEmitPing = allowPing;
            }

            _spawnTimer -= dt;
            if (_spawnTimer <= 0f && _marks.Count < FishingBalanceConfig.SonarMaxMarks)
            {
                bool isBoss = rng.NextFloat() < FishingBalanceConfig.SonarBossSpawnChance;
                AddMark(kayakX + rng.Range(240f, 680f), rng.Range(0.22f, 0.80f), isBoss);
                _spawnTimer = rng.Range(2.4f, 4.2f);
            }

            for (int i = _marks.Count - 1; i >= 0; i--)
            {
                var mark = _marks[i];
                mark.WorldX -= dt * FishingBalanceConfig.SonarDriftSpeed;

                float relX = mark.WorldX - kayakX;
                if (relX < FishingBalanceConfig.SonarDespawnRelativeX)
                {
                    _marks.RemoveAt(i);
                }
            }
        }

        public bool TryFindMarkUnderKayak(float kayakX, out bool isBoss)
        {
            for (int i = 0; i < _marks.Count; i++)
            {
                if (CoreMath.Abs(_marks[i].WorldX - kayakX) < FishingBalanceConfig.SonarHitHalfWidth)
                {
                    isBoss = _marks[i].IsBoss;
                    return true;
                }
            }
            isBoss = false;
            return false;
        }

        private void AddMark(float worldX, float depth, bool isBoss)
        {
            _marks.Add(new SonarMark
            {
                Id = _nextMarkId++,
                WorldX = worldX,
                Depth = CoreMath.Clamp(depth, 0.18f, 0.82f),
                IsBoss = isBoss
            });
        }
    }
}
