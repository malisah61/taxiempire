using System;
using System.Collections.Generic;
using UnityEngine;

namespace Taxi
{
    public sealed class CityGame : MonoBehaviour
    {
        public Camera view;
        public FleetSettings settings;
        public GameObject carPrefab, riderPrefab;
        public CityHud hud;
        public Dispatch Simulation { get; private set; }
        public string TestDirectory { private get; set; }

        SaveStore store;
        Transform car;
        readonly Transform[] people = new Transform[5];
        readonly Queue<(float time, long net)> history = new Queue<(float,long)>();
        long minute;
        bool follow, paused, dirty, saveError;
        float accumulator, nextSave, nextDisplay, until;
        string message;
        Vector3 cameraOffset;
        static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        void Start()
        {
            hud.EnableTouch();
            try
            {
                var roads = new RoadGraph();
                store = new SaveStore(TestDirectory ?? Application.persistentDataPath, roads);
                Simulation = new Dispatch(roads, settings.balance, store.Load());
            }
            catch (Exception ex)
            {
                Debug.LogError("Startup blocked: " + ex.GetType().Name);
                hud.notice.text = "Kayıt açılamadı / Load failed";
                hud.languageButton.interactable = hud.focusButton.interactable =
                    hud.claimButton.interactable = hud.upgradeButton.interactable = false;
                enabled = false;
                return;
            }
            Application.targetFrameRate = settings.frameRate;
            cameraOffset = view.transform.position;
            car = Instantiate(carPrefab, transform).transform;
            for (int i=0; i<people.Length; i++)
                people[i] = Instantiate(riderPrefab, transform).transform;
            var sim = Simulation;
            var d = sim.Data;
            sim.Paid += Paid;
            hud.languageButton.onClick.AddListener(() => { d.english = !d.english; Changed(); });
            hud.focusButton.onClick.AddListener(() => { follow = !follow; Refresh(); });
            hud.upgradeButton.onClick.AddListener(() => { if (sim.Upgrade()) Changed(); });
            hud.claimButton.onClick.AddListener(() => { if (sim.Claim()) Changed(); });
            hud.closeButton.onClick.AddListener(() => hud.popup.SetActive(false));
            if (store.Recovered) Show(d.english ? "Backup restored" : "Yedek geri yüklendi");
            Resume();
            Draw(1);
        }

        void Resume()
        {
            paused = false;
            long income = Offline.Collect(Simulation, settings.balance, Now);
            Save();
            hud.OfflineReport(income, Simulation.Data.english);
            Refresh();
        }

        void Changed()
        {
            until = 0;
            Save();
            Refresh();
        }

        void Paid(long net)
        {
            history.Enqueue((Time.unscaledTime,net));
            minute += net;
            Show((net >= 0 ? "+" : "") + (net / 100m).ToString("N2") + " TL");
            dirty = true;
        }

        void Show(string text)
        {
            message = text;
            until = Time.unscaledTime + 3;
        }

        void Save()
        {
            if (Simulation == null) return;
            var d = Simulation.Data;
            d.utc = Math.Max(d.utc, Now);
            try
            {
                store.Save(d);
                saveError = false;
            }
            catch (Exception ex)
            {
                if (!saveError) Debug.LogError("Save failed: " + ex.GetType().Name);
                saveError = true;
            }
            nextSave = Time.unscaledTime + 15;
            dirty = false;
        }

        void OnApplicationPause(bool value)
        {
            if (Simulation == null || paused == value) return;
            if (value) { Save(); paused = true; }
            else Resume();
        }

        void OnApplicationQuit() { if (!paused) Save(); }

        void Update()
        {
            if (paused) return;
            accumulator += Mathf.Min(Time.unscaledDeltaTime, .5f);
            while (accumulator >= .1f)
            {
                Simulation.Tick();
                accumulator -= .1f;
            }
            if (dirty || Time.unscaledTime >= nextSave) Save();
            if (Time.unscaledTime >= nextDisplay) Refresh();
            Draw(1 - Mathf.Exp(-18 * Time.unscaledDeltaTime));
        }

        void Refresh()
        {
            while (history.Count > 0 && Time.unscaledTime - history.Peek().time >= 60)
                minute -= history.Dequeue().net;
            string info = until > Time.unscaledTime ? message : null;
            if (saveError) info = Simulation.Data.english ? "Save failed" : "Kayıt hatası";
            hud.Render(Simulation, follow, info, minute, settings.balance.firstMission);
            nextDisplay = Time.unscaledTime + .3f;
        }

        void Draw(float blend)
        {
            var sim = Simulation;
            var d = sim.Data;
            var start = CityLayout.Position(sim.Roads, d.node);
            var end = CityLayout.Position(sim.Roads, sim.NextNode);
            float t = (d.progress + accumulator * 10 * sim.Speed) / Dispatch.Block;
            car.position = Vector3.Lerp(start, end, t);
            if (start != end) car.rotation = Quaternion.Slerp(car.rotation, Quaternion.LookRotation(end-start), blend);
            int used = 0;
            foreach (var r in d.queue) Person(used++, r.from);
            if (d.phase == Phase.GoingToPickup || d.phase == Phase.PickingUpPassenger)
                Person(used++, d.job.from);
            if (d.phase == Phase.DroppingOffPassenger) Person(used++, d.job.to);
            while (used < people.Length) people[used++].gameObject.SetActive(false);
            float size = follow ? 20 : Mathf.Max(49, 41 / Mathf.Max(.1f,view.aspect));
            view.orthographicSize = Mathf.Lerp(view.orthographicSize,size,blend*.35f);
            view.transform.position = Vector3.Lerp(view.transform.position,
                cameraOffset + (follow ? car.position : Vector3.zero), blend*.35f);
        }

        void Person(int index, int node)
        {
            var rider = people[index];
            rider.gameObject.SetActive(true);
            rider.position = CityLayout.Position(Simulation.Roads,node) +
                new Vector3(1.58f, .14f + .09f*Mathf.Sin(Time.time*4+index), -1.58f);
        }
    }
}
