using UnityEngine;

namespace Westline
{
    internal static class MallPricing
    {
        public const int ComfortableShare = 25;

        public static int TicketCents(int baseTicket, int share) =>
            (baseTicket * (100 + Pressure(share) * 2) + 50) / 100;

        public static bool AcceptsPrice(int share, float roll) =>
            Pressure(share) == 0 || roll < 1f - Pressure(share) * 0.03f;

        private static int Pressure(int share) => Mathf.Max(0, share - ComfortableShare);
    }
}
