using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal sealed class MallTransitLobby : MonoBehaviour
    {
        private TextMesh service;
        private Renderer signal;
        private Material openSignal;
        private Material closedSignal;
        private AudioSource arrivalSound;
        private readonly Transform[] doors = new Transform[2];
        private float holdUntil, openAmount;

        internal Vector2Int Cell { get; private set; }
        internal Transform ArrivalPoint { get; private set; }
        internal int Arrivals { get; private set; }
        internal ParcelDesk Post { get; private set; }

        internal static void Build(Transform section, MallArt art, Vector2Int cell, Vector2Int connection)
        {
            float yaw = Mathf.Atan2(connection.x, connection.y) * Mathf.Rad2Deg;
            var location = Quaternion.Euler(0, yaw, 0) * new Vector3(20.5f, 0, 15.15f);
            var approach = Group(section, "Shuttle arrivals hall", location, yaw + 90f);
            var lobby = approach.gameObject.AddComponent<MallTransitLobby>();
            lobby.Cell = cell;
            lobby.Post=ParcelDesk.Platform(approach,art);
            lobby.openSignal = art.Mint;
            lobby.closedSignal = art.Mustard;

            Block(approach, "Terminal floor", new(0, 0.013f, -0.2f), new(7.3f, 0.025f, 7.6f), art.Plaster);
            Block(approach, "Recessed back wall", new(0, 1.65f, 2.45f), new(6.5f, 3.3f, 0.19f), art.Teal, true);
            Block(approach, "Arrival alcove insert", new(0, 1.51f, 2.337f), new(3.26f, 3.03f, 0.045f), art.Ink);
            Block(approach, "Shuttle canopy", new(0, 3.21f, 0.99f), new(6.72f, 0.18f, 3.12f), art.Teal);
            Block(approach, "Station strip light", new(0, 3.09f, 0.22f), new(3.85f, 0.07f, 0.27f), art.Lamp);
            for (int side = -1; side <= 1; side += 2)
            {
                Block(approach, "Terminal column", new(side * 1.59f, 1.46f, -0.24f), new(0.19f, 2.93f, 0.37f), art.Ink, true);
                Block(approach, "Side partition", new(side * 3.14f, 1.47f, 1.04f), new(0.17f, 2.93f, 2.85f), art.Teal, true);
                Block(approach, "Station wall panel", new(side * 2.36f, 1.37f, -0.24f), new(1.36f, 2.74f, 0.17f), art.Cream, true);
                Block(approach, "Queue rail", new(side * 1.71f, 0.75f, -1.63f), new(0.095f, 0.10f, 2.31f), art.Mustard, true);
                for (int post = -1; post <= 1; post += 2)
                    Block(approach, "Queue post", new(side * 1.71f, 0.37f, -1.63f + post * 1.06f),
                        new(0.12f, 0.75f, 0.12f), art.Ink, true);
            }
            Block(approach, "Arrivals sign backing", new(0, 3.27f, -0.58f), new(6.7f, 0.73f, 0.18f), art.Ink);
            art.Lettering(approach, "SHUTTLE ARRIVALS", new(0, 3.27f, -0.688f), 0.091f, art.Cream.color);
            var status = Group(approach, "Arrival service board", new(2.34f, 1.97f, -0.36f));
            Block(status, "Service information backing", Vector3.zero, new(1.21f, 0.72f, 0.08f), art.Ink);
            lobby.service = art.Lettering(status, "", new(0, -0.09f, -0.055f), 0.025f, art.Cream.color);
            lobby.signal = Block(status, "Service signal", new(0, 0.225f, -0.055f), new(0.84f, 0.055f, 0.032f), art.Mustard)
                .GetComponent<Renderer>();
            var station = Group(approach,"Station platform",Vector3.zero);
            Block(station,"Platform edge",new(0,.012f,-3.72f),new(12.2f,.026f,.27f),art.Mustard);
            Block(station,"Guide rail",new(0,.011f,-8.5f),new(.16f,.02f,8.8f),art.Mustard);
            for (int side=-1; side<=1; side+=2)
            {
                float x = side * 4.69f;
                var cab = Group(station,"Passenger car",new(x,0,1.11f));
                art.Beveled(cab,"Car body",new(0,1.55f,0),new(3.19f,2.96f,2.77f),art.Cream);
                Block(cab,"Solid side",new(0,1.4f,0),new(3.04f,2.8f,2.6f),art.Cream,true);
                Block(cab,"Service stripe",new(0,.86f,-1.388f),new(3.12f,.33f,.04f),art.Teal);
                Block(cab,"Destination lights",new(0,2.71f,-1.4f),new(2.66f,.069f,.05f),art.Lamp);
                for (int win=-1;win<=1;win++)
                {
                    Block(cab,"Glazing",new(win*.97f,1.88f,-1.407f),new(.88f,1.07f,.055f),art.Navy);
                    Block(cab,"Reflection",new(win*.97f,2.19f,-1.44f),new(.78f,.12f,.02f),art.Teal);
                }
                var panel = lobby.doors[(side+1)/2] = Group(approach,"Sliding door",new(side*.748f,0,-.17f));
                Block(panel,"Sliding panel",new(0,1.42f,0),new(1.496f,2.84f,.087f),art.Teal);
                Block(panel,"Door window",new(0,1.86f,-.052f),new(1.11f,1.04f,.02f),art.Navy);
                Block(panel,"Door stripe",new(0,.89f,-.059f),new(1.49f,.18f,.023f),art.Mustard);
                for(int row=0;row<3;row++)
                {
                    var bench = Group(station,"Platform seating",new(side*4.64f,0,-1.8f-row*2.24f));
                    Block(bench,"Bench",new(0,.43f,0),new(2.41f,.18f,.65f),art.Navy,true);
                    Block(bench,"Back",new(0,.85f,.32f),new(2.41f,.75f,.103f),art.Teal,true);
                    for(int i=-1;i<=1;i++)
                        Block(bench,"Seat",new(i*.79f,.34f,0),new(.67f,.58f,.58f),art.Navy);
                }
            }
            art.BatchFixtures(station,releaseWithScope:true);
            lobby.ArrivalPoint = Group(approach, "Shuttle passenger arrival", new(0, 0.04f, 1.46f), 180f);
            lobby.Write("Service closed", false);
        }

        internal void ResetArrivals() => Arrivals = 0;
        internal void RestoreArrivals(int count) => Arrivals = count;

        internal void SetArrivalSound(AudioSource source) => arrivalSound = source;

        internal void RecordArrival()
        {
            Arrivals++;
            holdUntil = Time.time + 3.5f;
            if (Arrivals == 1 && arrivalSound != null)
                arrivalSound.Play();
            Write($"Running\n{Arrivals} arrived", true);
        }

        private void Update()
        {
            float next = Mathf.MoveTowards(openAmount, Time.time < holdUntil ? 1f : 0f, Time.deltaTime*4f);
            if (openAmount == next) return;
            openAmount = next;
            for(int i=0;i<2;i++)
                doors[i].localPosition = new((2*i-1)*(.748f+1.53f*next),0,-.17f);
        }

        internal void Write(string status, bool open)
        {
            service.text = status;
            signal.sharedMaterial = open ? openSignal : closedSignal;
        }
    }
}
