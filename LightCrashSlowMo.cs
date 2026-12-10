using System;
using GTA;
using GTA.Math;
using GTA.Native;

public class LightCrashSlowMo : Script
{
    // --- PENGATURAN (Bisa diubah sesuai selera) ---
    private const float MinTriggerSpeed = 16.0f;       // Kecepatan minimal sebelum tabrakan (16 m/s = ~58 km/jam)
    private const float SpeedDropThreshold = 8.0f;     // Penurunan kecepatan depan (8 m/s = ~29 km/jam)
    private const float SideImpactThreshold = 6.5f;    // Kekuatan hentakan samping mendadak (6.5 m/s)
    private const float SlowMotionScale = 0.35f;       // Kecepatan waktu saat slow-mo (0.35 = 35% kecepatan normal)
    private const int SlowMotionDurationMs = 2200;     // Durasi slow-mo dalam milidetik (2.2 detik)
    private const int CooldownMs = 5000;               // Jeda minimal sebelum bisa aktif lagi (5 detik)

    private float _lastSpeed = 0f;
    private Vector3 _lastVelocity = Vector3.Zero;
    private int _lastVehicleHandle = 0;
    private int _slowMoEndTime = 0;
    private int _nextAllowedTime = 0;
    private bool _isSlowMoActive = false;

    public LightCrashSlowMo()
    {
        Interval = 50; // Cek setiap 50 ms (tetap hemat CPU di iPhone 13)
        Tick += OnTick;
        Aborted += OnAborted;
    }

    private void OnTick(object sender, EventArgs e)
    {
        int now = Game.GameTime;

        if (_isSlowMoActive)
        {
            if (now >= _slowMoEndTime)
            {
                ResetTimeScale();
            }
            return;
        }

        Ped player = Game.Player.Character;
        if (player == null || !player.IsInVehicle())
        {
            _lastSpeed = 0f;
            _lastVelocity = Vector3.Zero;
            _lastVehicleHandle = 0;
            return;
        }

        Vehicle veh = player.CurrentVehicle;
        if (veh == null || !veh.Exists())
        {
            _lastSpeed = 0f;
            _lastVelocity = Vector3.Zero;
            return;
        }

        // Reset referensi jika pemain baru ganti kendaraan
        if (veh.Handle != _lastVehicleHandle)
        {
            _lastVehicleHandle = veh.Handle;
            _lastSpeed = veh.Speed;
            _lastVelocity = veh.Velocity;
            return;
        }

        float currentSpeed = veh.Speed;
        Vector3 currentVelocity = veh.Velocity;

        // 1. Deteksi tabrakan depan (kecepatan maju anjlok mendadak)
        float speedDrop = _lastSpeed - currentSpeed;

        // 2. Deteksi senggolan keras di samping (perubahan arah/vektor kecepatan mendadak)
        float impactForce = (_lastVelocity - currentVelocity).Length();

        if (now >= _nextAllowedTime &&
            _lastSpeed >= MinTriggerSpeed &&
            veh.HasCollided &&
            (speedDrop >= SpeedDropThreshold || impactForce >= SideImpactThreshold))
        {
            StartSlowMo(now);
        }

        _lastSpeed = currentSpeed;
        _lastVelocity = currentVelocity;
    }

    private void StartSlowMo(int now)
    {
        _isSlowMoActive = true;
        _slowMoEndTime = now + SlowMotionDurationMs;
        _nextAllowedTime = _slowMoEndTime + CooldownMs;

        Game.TimeScale = SlowMotionScale;
        Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "SMALL_EXPLOSION_SHAKE", 0.45f);
    }

    private void ResetTimeScale()
    {
        _isSlowMoActive = false;
        Game.TimeScale = 1.0f;
    }

    private void OnAborted(object sender, EventArgs e)
    {
        ResetTimeScale();
    }
}