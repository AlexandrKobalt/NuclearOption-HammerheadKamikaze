using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Terminal
{
    /// <summary>Text typed out over time: hand it the strings in order, get back what is printed by now.</summary>
    internal struct Typer
    {
        private int _left;

        public Typer(float elapsed, float charactersPerSecond)
        {
            _left = Mathf.Max(0, Mathf.FloorToInt(elapsed * charactersPerSecond));
        }

        public string Next(string text)
        {
            string part = text.Substring(0, Mathf.Min(_left, text.Length));
            _left = Mathf.Max(0, _left - text.Length);
            return part;
        }
    }
}
