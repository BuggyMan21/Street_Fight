using UnityEngine;

namespace VibeFighter
{
    public class CpuBrain
    {
        private float _nextDecisionTime;
        private float _holdUntil;
        private int _moveDir;
        private bool _holdBlock;

        public FighterInputState Evaluate(float time, FighterController self, FighterController opponent)
        {
            var input = new FighterInputState();
            if (self == null || opponent == null) return input;

            float dist = Mathf.Abs(opponent.PosX - self.PosX);
            int dirToOpponent = opponent.PosX >= self.PosX ? 1 : -1;

            if (self.IsMeterReady && dist < 2.6f && Random.value < 0.04f)
            {
                input.special = true;
                return input;
            }

            if (time >= _nextDecisionTime)
            {
                Decide(time, dist, dirToOpponent, opponent.IsAttacking, ref input);
                _nextDecisionTime = time + Random.Range(0.28f, 0.72f);
            }

            if (time < _holdUntil)
            {
                if (_moveDir < 0) input.left = true;
                else if (_moveDir > 0) input.right = true;
                input.block = _holdBlock;
            }
            else
            {
                _moveDir = 0;
                _holdBlock = false;
            }

            return input;
        }

        void Decide(float time, float dist, int dirToOpponent, bool opponentAttacking, ref FighterInputState input)
        {
            if (opponentAttacking && dist < 2.4f && Random.value < 0.48f)
            {
                _holdBlock = true;
                _moveDir = 0;
                _holdUntil = time + Random.Range(0.22f, 0.45f);
                return;
            }

            if (dist > 2.4f)
            {
                _moveDir = dirToOpponent;
                _holdBlock = false;
                _holdUntil = time + Random.Range(0.3f, 0.65f);
                if (Random.value < 0.14f) input.jump = true;
                return;
            }

            float roll = Random.value;
            if (roll < 0.34f)
            {
                input.light = true;
            }
            else if (roll < 0.60f)
            {
                input.heavy = true;
            }
            else if (roll < 0.72f)
            {
                input.jump = true;
                _moveDir = dirToOpponent;
                _holdUntil = time + 0.35f;
            }
            else if (roll < 0.88f)
            {
                _moveDir = Random.value < 0.55f ? dirToOpponent : -dirToOpponent;
                _holdBlock = false;
                _holdUntil = time + Random.Range(0.2f, 0.45f);
            }
            else
            {
                _holdBlock = true;
                _moveDir = 0;
                _holdUntil = time + Random.Range(0.25f, 0.45f);
            }
        }
    }
}
