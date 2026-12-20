using System.Collections.Generic;
using System.Windows.Forms;

namespace PacMan.Core
{
    public class InputManager
    {
        private readonly HashSet<Keys> _pressedKeys = new HashSet<Keys>();

        public void KeyDown(Keys key)
        {
            _pressedKeys.Add(key);
        }

        public void KeyUp(Keys key)
        {
            _pressedKeys.Remove(key);
        }

        public void Clear()
        {
            _pressedKeys.Clear();
        }

        public bool IsKeyDown(Keys key)
        {
            return _pressedKeys.Contains(key);
        }

        public (int dx, int dy) GetMovementDirection(bool playerTwo = false, bool twoPlayerMode = false)
        {
            if (playerTwo)
            {
                if (IsKeyDown(Keys.Up)) return (0, -1);
                if (IsKeyDown(Keys.Down)) return (0, 1);
                if (IsKeyDown(Keys.Left)) return (-1, 0);
                if (IsKeyDown(Keys.Right)) return (1, 0);
                return (0, 0);
            }

            if (IsKeyDown(Keys.W) || (!twoPlayerMode && IsKeyDown(Keys.Up))) return (0, -1);
            if (IsKeyDown(Keys.S) || (!twoPlayerMode && IsKeyDown(Keys.Down))) return (0, 1);
            if (IsKeyDown(Keys.A) || (!twoPlayerMode && IsKeyDown(Keys.Left))) return (-1, 0);
            if (IsKeyDown(Keys.D) || (!twoPlayerMode && IsKeyDown(Keys.Right))) return (1, 0);
            return (0, 0);
        }
    }
}
