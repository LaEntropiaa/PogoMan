using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Segunda tanda: catálogo de 29 objetos. Mismas reglas que el resto de ItemEffects:
// cada copia suma, y el daño se basa en PogoDamage (daño del pogo) o en la onda/escupitajo.
public partial class ItemEffects
{
    public const string Manzana = "manzana_de_newton";
    public const string Tuberculosis = "tuberculosis";
    public const string Gato = "gato_de_schrodinger";
    public const string Mascara = "mascara_de_piedra";
    public const string Diamante = "diamante_irrompible";
    public const string Tendencia = "tendencia_de_batalla";
    public const string Ram = "memorias_ram_ddr5";
    public const string Tableta = "tableta_de_comandos";
    public const string Clavo = "clavo_de_regreso";
    public const string Pendulo = "pendulo_chueco";
    public const string Testamento = "testamento_en_blanco";
    public const string Suela = "suela_de_chicle";
    public const string CajaMusica = "caja_de_musica_descompuesta";
    public const string UltimoPiso = "ultimo_piso";
    public const string SilbatoPerros = "silbato_de_perros_muertos";
    public const string Colmillo = "colmillo_flojo";
    public const string Cinturon = "cinturon_de_seguridad";
    public const string Concha = "concha_de_caracol_sordo";
    public const string Diente = "ultimo_diente_de_leche";
    public const string Vidrio = "vidrio_de_repuesto";
    public const string Freno = "freno_de_mano";
    public const string Canica = "canica_de_mercurio";
    public const string ResorteEnvidioso = "resorte_del_envidioso";
    public const string Aguja = "aguja_de_tocadiscos";
    public const string Pulmon = "pulmon_de_acordeon";
    public const string Recibo = "recibo_sin_pagar";
    public const string Fotografia = "fotografia_velada";
    public const string Parpado = "parpado_de_laton";
    public const string Campana = "campana_de_pavimento";

    private static readonly Color Gold = new Color(1f, 0.85f, 0.35f);
    private static readonly Color Bone = new Color(0.95f, 0.93f, 0.85f);
    private static readonly Color Glass = new Color(0.6f, 0.95f, 1f);

    // Estado de la segunda tanda
    private float apexY;
    private float mascaraBudget;
    private float tabletaTimer = -1f;
    private EnemyTracker lastStomped;
    private float lastStompTime = -10f;
    private float suelaReady;
    private bool suelaArmed;
    private readonly List<Vector3> cajaNotes = new List<Vector3>();
    private EnemyTracker silbatoMark;
    private float silbatoReady;
    private readonly Dictionary<EnemyTracker, int> fangs = new Dictionary<EnemyTracker, int>();
    private float conchaReady, dienteReady, vidrioReady, agujaReady, campanaReady, gatoReady;
    private int envidiosoCount, canicaVolleys, pulmonCharges;
    private readonly List<EnemyTracker> campanaHits = new List<EnemyTracker>();
    private float campanaWindow;
    private EnemyTracker collector;
    private float collectorUntil;

    public static bool IsSmall(EnemyTracker e) =>
        e != null && !e.IsBoss && e.GetComponent<Guardian>() == null && e.GetComponent<DevilBoss>() == null;

    // Manzana de Newton: más daño del pisotón entre más alto vengas cayendo.
    private float NewtonFactor
    {
        get
        {
            int n = Count(Manzana);
            if (n <= 0 || player == null) return 1f;
            float drop = apexY - player.transform.position.y;
            return 1f + Mathf.Clamp01((drop - 1.5f) / 6f) * (0.5f + 0.5f * n);
        }
    }

    // Párpado de Latón: mientras haya escudo se guardan las salvas.
    public bool ParpadoHolding => Count(Parpado) > 0 && PlayerVitals.Instance != null && PlayerVitals.Instance.TotalShield > 0.5f;
    public int ParpadoCapacity => 4 + 2 * Count(Parpado);

    private void Start29()
    {
        PlayerVitals.ShieldBroken += OnShieldBroken29;
        SpitProjectile.DirectHit += OnSpitHit29;
        if (PogoShockwave.Instance != null)
            PogoShockwave.Instance.Fired += OnWave29;
    }

    private void OnDestroy29()
    {
        PlayerVitals.ShieldBroken -= OnShieldBroken29;
        SpitProjectile.DirectHit -= OnSpitHit29;
        if (PogoShockwave.Instance != null)
            PogoShockwave.Instance.Fired -= OnWave29;
    }

    private void OnItemAdded29(ItemDefinition item, int count)
    {
        PlayerStats stats = PlayerStats.Instance;
        PlayerVitals vitals = PlayerVitals.Instance;
        switch (item.id)
        {
            case Tuberculosis:
                stats?.AddPercent(PogoStat.PogoDamage, 0.5f);
                stats?.AddPercent(PogoStat.SpitDamage, 0.5f);
                stats?.AddPercent(PogoStat.WaveDamage, 0.5f);
                break;
            case Mascara:
                if (vitals != null) vitals.NoRegen = true;
                break;
            case Diamante:
                stats?.AddFlat(PogoStat.Regeneration, 2f);
                break;
            case Tendencia:
                stats?.AddPercent(PogoStat.MoveSpeed, 0.15f);
                stats?.AddFlat(PogoStat.WaveCount, 1f);
                stats?.AddPercent(PogoStat.WaveRate, 0.15f);
                stats?.AddPercent(PogoStat.WaveDamage, 0.15f);
                break;
            case Ram:
                stats?.AddCoins(400);
                if (player != null) ItemFx.Burst(player.transform.position + Vector3.up, 40, 0.6f, Gold, fxMaterial, 6f, 0.4f, 0.6f);
                Play(coinThrowClip, 1.2f, 0.8f);
                break;
            case Tableta:
                tabletaTimer = TabletaInterval;
                break;
        }
    }

    private float TabletaInterval => Mathf.Max(45f, 90f - 15f * (Count(Tableta) - 1));

    // ------------------------------------------------------------------ cada paso / cada frame
    private void Fixed29(bool grounded)
    {
        if (player == null) return;
        float y = player.transform.position.y;
        apexY = grounded ? y : Mathf.Max(apexY, y);
    }

    private void Update29()
    {
        if (player == null || PogoBridge.IsDead(player)) return;
        float dt = Time.deltaTime;

        // Tuberculosis: tos constante, pero sola no te remata.
        int tb = Count(Tuberculosis);
        if (tb > 0)
        {
            float h = PogoBridge.Health(player);
            if (h > 1f) PogoBridge.SetFloat(player, "currentHealth", Mathf.Max(1f, h - tb * dt));
        }

        mascaraBudget = Mathf.Min(6f * Mathf.Max(1, Count(Mascara)), mascaraBudget + 6f * dt);

        // Tableta de Comandos: /kill a los demonios normales cerca.
        if (Count(Tableta) > 0 && (tabletaTimer -= dt) <= 0f)
        {
            tabletaTimer = TabletaInterval;
            Vector3 c = player.transform.position;
            foreach (EnemyTracker e in new List<EnemyTracker>(EnemyTracker.All))
                if (IsSmall(e) && !e.IsDead && !e.IsElite && (e.Center - c).sqrMagnitude < 64f)
                    e.Hit(e.Health + 1f);
            ItemFx.Burst(c + Vector3.up * 0.5f, 60, 8f, new Color(0.3f, 1f, 0.4f), fxMaterial, 2f, 0.5f, 0.5f);
            DamageNumbers.ShowText(c + Vector3.up * 2.4f, "/kill @e", new Color(0.4f, 1f, 0.5f));
            Play(explodeClip, 1.6f, 0.6f);
        }

        // Campana: la ventana para pisar 3 demonios distintos se cierra.
        if (campanaHits.Count > 0 && Time.time > campanaWindow) campanaHits.Clear();

        // Recibo Sin Pagar: o matas al cobrador o te cobra a ti.
        if (collectorUntil > 0f)
        {
            if (collector == null || collector.IsDead) PayReceipt();
            else if (Time.time > collectorUntil)
            {
                collectorUntil = 0f;
                collector = null;
                DamageNumbers.ShowText(player.transform.position + Vector3.up * 2.2f, "¡COBRADO!", new Color(1f, 0.3f, 0.3f));
                player.TakeDamage(9999f);
            }
            else if (Time.frameCount % 12 == 0)
                ItemFx.Burst(collector.Center + Vector3.up * 1.6f, 6, 0.2f, new Color(1f, 0.2f, 0.2f), fxMaterial, 2f, 0.3f, 0.3f);
        }
    }

    private void Landed29()
    {
        if (suelaArmed)
        {
            suelaArmed = false;
            Vector3 dir = FlatForward();
            Piercer.Fire(Feet + Vector3.up * 0.5f + dir * 0.6f, dir, PogoDamage * (0.8f + 0.2f * Count(Suela)), 6, 14f, new Color(1f, 0.5f, 0.8f), fxMaterial);
            Play(rocketClip, 1.3f, 0.6f);
        }
    }

    private Vector3 FlatForward()
    {
        Vector3 d = playerBody != null ? playerBody.linearVelocity : Vector3.zero;
        d.y = 0f;
        if (d.sqrMagnitude < 1f) { d = player.transform.forward; d.y = 0f; }
        return d.normalized;
    }

    // ------------------------------------------------------------------ pisotones y bajas
    private void Stomp29(EnemyTracker enemy, float damage)
    {
        if (enemy == null) return;
        Vector3 at = enemy.Center;

        // Péndulo Chueco: dos demonios distintos en 2 s → cuchilla entre ellos.
        if (Count(Pendulo) > 0 && lastStomped != null && lastStomped != enemy && !lastStomped.IsDead && Time.time - lastStompTime <= 2f)
        {
            Blade(lastStomped.Center, at, PogoDamage * (0.8f + 0.2f * (Count(Pendulo) - 1)));
            lastStomped = null;
        }
        else { lastStomped = enemy; }
        lastStompTime = Time.time;

        // Suela de Chicle: el demonio se te pega y lo avientas al caer.
        if (Count(Suela) > 0 && !suelaArmed && Time.time >= suelaReady && IsSmall(enemy))
        {
            suelaArmed = true;
            suelaReady = Time.time + Mathf.Max(3f, 6f - Count(Suela));
        }

        // Caja de Música: al cuarto pisotón repite los cuatro golpes.
        if (Count(CajaMusica) > 0)
        {
            cajaNotes.Add(at);
            Play(fairyShotClip, 0.9f + cajaNotes.Count * 0.15f, 0.5f);
            if (cajaNotes.Count >= 4)
            {
                StartCoroutine(Replay(new List<Vector3>(cajaNotes), PogoDamage * (0.6f + 0.2f * (Count(CajaMusica) - 1))));
                cajaNotes.Clear();
            }
        }

        // Colmillo Flojo: se clavan colmillos que arranca el escupitajo.
        if (Count(Colmillo) > 0)
        {
            fangs.TryGetValue(enemy, out int f);
            fangs[enemy] = Mathf.Min(3, f + 1);
        }

        // Resorte del Envidioso: cada 3 pisotones el demonio sale volando y cae aplastando.
        if (Count(ResorteEnvidioso) > 0 && IsSmall(enemy) && ++envidiosoCount % 3 == 0)
            StartCoroutine(EnvyDrop(at, PogoDamage * (0.7f + 0.2f * (Count(ResorteEnvidioso) - 1))));

        // Campana de Pavimento: 3 demonios distintos en 4 s.
        if (Count(Campana) > 0 && Time.time >= campanaReady && !campanaHits.Contains(enemy))
        {
            if (campanaHits.Count == 0) campanaWindow = Time.time + 4f;
            campanaHits.Add(enemy);
            if (campanaHits.Count >= 3)
            {
                campanaHits.Clear();
                campanaReady = Time.time + Mathf.Max(10f, 18f - 3f * (Count(Campana) - 1));
                StartCoroutine(BellRush());
            }
        }
    }

    private void Killed29(EnemyTracker enemy, HitSource source)
    {
        if (enemy == null) return;
        fangs.Remove(enemy);

        // Máscara de Piedra: cada baja cura (con tope por segundo).
        int m = Count(Mascara);
        if (m > 0 && mascaraBudget >= 1f && PlayerVitals.Instance != null)
        {
            mascaraBudget -= 1f;
            PlayerVitals.Instance.Heal(1f * m);
        }

        // Testamento en Blanco: el que muere aplastado le hereda daño al más cercano.
        int t = Count(Testamento);
        if (t > 0 && source == HitSource.Stomp)
        {
            EnemyTracker heir = Nearest(enemy.Center, 8f, new[] { enemy });
            if (heir != null)
            {
                heir.Hit(PogoDamage * (0.5f + 0.25f * (t - 1)));
                ItemFx.Burst(heir.Center + Vector3.up, 14, 0.3f, Bone, fxMaterial, 4f, 0.4f, 0.5f);
            }
        }
    }

    private void Volley29(SpitProjectile central)
    {
        // Canica de Mercurio: cada cuarta salva rueda una canica que atraviesa.
        if (Count(Canica) > 0 && ++canicaVolleys % 4 == 0)
        {
            EnemyTracker target = Nearest(player.transform.position, 12f);
            Vector3 dir = target != null ? target.Center - player.transform.position : FlatForward();
            dir.y = 0f;
            Piercer.Fire(Feet + Vector3.up * 0.3f, dir.normalized, PogoDamage * (0.9f + 0.2f * (Count(Canica) - 1)), 5, 10f, new Color(0.8f, 0.85f, 0.9f), fxMaterial);
        }

        // Pulmón de Acordeón: las cargas de los saltos empujan a los demonios.
        if (pulmonCharges > 0)
        {
            int c = pulmonCharges;
            pulmonCharges = 0;
            Vector3 p = player.transform.position;
            foreach (EnemyTracker e in new List<EnemyTracker>(EnemyTracker.All))
            {
                if (!IsSmall(e) || e.IsDead) continue;
                Vector3 d = e.Center - p; d.y = 0f;
                if (d.magnitude > 6f) continue;
                e.Hit(PogoDamage * 0.1f * c);
                var body = e.GetComponent<Rigidbody>();
                if (body != null && !body.isKinematic)
                    body.linearVelocity = d.normalized * (4f * c) + Vector3.up * 3f;
            }
            ItemFx.Burst(p + Vector3.up * 0.5f, 30, 1f, new Color(0.9f, 0.8f, 0.6f), fxMaterial, 8f, 0.4f, 0.4f);
        }
    }

    private void AirJump29()
    {
        if (Count(Pulmon) > 0) pulmonCharges = Mathf.Min(3, pulmonCharges + 1);
    }

    private void DashStarted29(Vector3 at)
    {
        // Aguja de Tocadiscos: el dash suelta una onda extra.
        if (Count(Aguja) > 0 && Time.time >= agujaReady)
        {
            agujaReady = Time.time + Mathf.Max(1.5f, 3f - 0.5f * (Count(Aguja) - 1));
            ShockRing.Spawn(GroundAt(at), PogoShockwave.Radius, PogoShockwave.Damage * 0.6f, 0.32f);
        }
    }

    private void DashEnded29(Vector3 at)
    {
        // Cinturón de Seguridad: sales del dash con más impulso.
        int n = Count(Cinturon);
        if (n > 0 && playerBody != null)
            playerBody.linearVelocity += FlatForward() * (3f * n);
    }

    // ------------------------------------------------------------------ escupitajo, onda y escudo
    private void OnSpitHit29(SpitProjectile p, EnemyTracker e, Vector3 at)
    {
        if (e == null) return;

        if (Count(Colmillo) > 0 && fangs.TryGetValue(e, out int f) && f > 0)
        {
            fangs.Remove(e);
            e.Hit(PogoDamage * 0.35f * f * (1f + 0.25f * (Count(Colmillo) - 1)));
            ItemFx.Burst(e.Center + Vector3.up, 8 * f, 0.3f, Bone, fxMaterial, 5f, 0.3f, 0.5f);
        }

        if (Count(SilbatoPerros) > 0 && Time.time >= silbatoReady && IsSmall(e))
        {
            silbatoMark = e;
            silbatoReady = Time.time + 6f;
            ItemFx.Burst(e.Center + Vector3.up * 1.4f, 10, 0.2f, new Color(0.7f, 0.9f, 1f), fxMaterial, 3f, 0.4f, 0.4f);
        }
    }

    private void OnWave29(Vector3 at)
    {
        float r = PogoShockwave.Radius, dmg = PogoShockwave.Damage;

        // Silbato de Perros Muertos: el marcado suelta su propia onda.
        if (silbatoMark != null && !silbatoMark.IsDead && (silbatoMark.Center - at).sqrMagnitude < r * r * 1.5f)
        {
            ShockRing.Spawn(GroundAt(silbatoMark.Center), r * 0.8f, dmg * (0.6f + 0.2f * (Count(SilbatoPerros) - 1)), 0.32f);
            silbatoMark = null;
        }

        // Concha de Caracol Sordo: el anillo se cierra y junta a los demonios.
        if (Count(Concha) > 0 && Time.time >= conchaReady)
        {
            conchaReady = Time.time + Mathf.Max(2.5f, 5f - (Count(Concha) - 1));
            StartCoroutine(ShellClose(at, r * 1.1f, dmg * (0.5f + 0.2f * (Count(Concha) - 1))));
        }
    }

    private void OnShieldBroken29()
    {
        if (player == null) return;

        // Vidrio de Repuesto: el escudo revienta en vidrios.
        if (Count(Vidrio) > 0 && Time.time >= vidrioReady)
        {
            vidrioReady = Time.time + 8f;
            Explode(player.transform.position, 4f, PogoDamage * (0.6f + 0.3f * (Count(Vidrio) - 1)), Glass);
            if (PlayerVitals.Instance != null) PlayerVitals.Instance.InvulnerableUntil = Time.time + 1f;
        }

        // Párpado de Latón: se abre el ojo y suelta todo lo guardado.
        SpitAttack spit = SpitAttack.Instance;
        if (Count(Parpado) > 0 && spit != null && spit.StoredVolleys > 0)
            StartCoroutine(EyeOpen(spit));
    }

    private void OnHealthLost29(float amount, bool periodic)
    {
        // Último Diente de Leche: debajo del 30 % se te cae un diente que cura.
        int n = Count(Diente);
        if (n <= 0 || player == null || Time.time < dienteReady) return;
        if (PogoBridge.Health(player) > PogoBridge.MaxHealth(player) * 0.3f) return;
        dienteReady = Time.time + 45f;
        Vector2 r = Random.insideUnitCircle.normalized * 2.5f;
        ToothPickup.Spawn(GroundAt(player.transform.position + new Vector3(r.x, 0f, r.y)), 25f + 10f * (n - 1), fxMaterial, healClip);
    }

    // ------------------------------------------------------------------ salvadas de muerte
    // Orden: Estampita (detiene el tiempo) → Recibo Sin Pagar → Gato de Schrödinger.
    private bool TrySurvive29()
    {
        if (player == null) return false;

        if (Count(Recibo) > 0 && collectorUntil <= 0f && RemoveOne(Recibo))
        {
            SurviveAtOne(1.5f);
            collector = null;
            float best = 25f * 25f;
            foreach (EnemyTracker e in EnemyTracker.All)
                if (IsSmall(e) && !e.IsDead && (e.Center - player.transform.position).sqrMagnitude < best)
                { best = (e.Center - player.transform.position).sqrMagnitude; collector = e; }
            if (collector != null)
            {
                collectorUntil = Time.time + 8f;
                DamageNumbers.ShowText(player.transform.position + Vector3.up * 2.2f, "¡PÁGALE AL COBRADOR!", new Color(1f, 0.4f, 0.3f));
            }
            return true;
        }

        int g = Count(Gato);
        if (g > 0 && Time.time >= gatoReady && Random.value < Mathf.Min(0.8f, 0.5f + 0.1f * (g - 1)))
        {
            gatoReady = Time.time + 20f;
            SurviveAtOne(1.5f);
            DamageNumbers.ShowText(player.transform.position + Vector3.up * 2.2f, "VIVO (POR AHORA)", new Color(0.9f, 0.8f, 1f));
            return true;
        }
        return false;
    }

    private void SurviveAtOne(float invulnerable)
    {
        PogoBridge.SetFloat(player, "currentHealth", 1f);
        if (PlayerVitals.Instance != null) PlayerVitals.Instance.InvulnerableUntil = Time.time + invulnerable;
        ItemFx.Burst(player.transform.position + Vector3.up, 40, 0.8f, new Color(0.9f, 0.85f, 1f), fxMaterial, 6f, 0.5f, 0.6f);
        Play(healClip, 0.8f, 0.9f);
    }

    private void PayReceipt()
    {
        collectorUntil = 0f;
        collector = null;
        PlayerVitals.Instance?.Heal(30f);
        DamageNumbers.ShowText(player.transform.position + Vector3.up * 2.2f, "DEUDA SALDADA", Gold);
        Play(coinThrowClip, 1f, 0.9f);
    }

    private bool RemoveOne(string id)
    {
        if (inventory == null) return false;
        foreach (ItemDefinition item in inventory.Items)
            if (item.id == id) return inventory.Remove(item);
        return false;
    }

    // ------------------------------------------------------------------ efectos con tiempo
    private void Blade(Vector3 a, Vector3 b, float damage)
    {
        foreach (EnemyTracker e in new List<EnemyTracker>(EnemyTracker.All))
        {
            if (e == null || e.IsDead) continue;
            Vector3 p = e.Center;
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(0.01f, ab.sqrMagnitude));
            if ((a + ab * t - p).sqrMagnitude < 1.44f) e.Hit(damage);
        }
        for (int i = 0; i <= 8; i++)
            ItemFx.Burst(Vector3.Lerp(a, b, i / 8f) + Vector3.up * 0.6f, 6, 0.15f, new Color(0.85f, 0.9f, 1f), fxMaterial, 3f, 0.3f, 0.4f);
        Play(explodeClip, 1.7f, 0.5f);
    }

    private IEnumerator Replay(List<Vector3> notes, float damage)
    {
        yield return new WaitForSeconds(0.4f);
        for (int i = 0; i < notes.Count; i++)
        {
            Explode(notes[i], StompRadius + 0.5f, damage, new Color(1f, 0.75f, 0.95f));
            Play(fairyShotClip, 1f + i * 0.2f, 0.7f);
            yield return new WaitForSeconds(0.18f);
        }
    }

    private IEnumerator EnvyDrop(Vector3 at, float damage)
    {
        ItemFx.Burst(at + Vector3.up, 10, 0.3f, new Color(0.6f, 1f, 0.5f), fxMaterial, 6f, 0.5f, 0.5f);
        yield return new WaitForSeconds(0.9f);
        Explode(GroundAt(at), 3f, damage, new Color(0.6f, 1f, 0.5f));
    }

    private IEnumerator ShellClose(Vector3 at, float radius, float damage)
    {
        yield return new WaitForSeconds(1.5f);
        foreach (EnemyTracker e in new List<EnemyTracker>(EnemyTracker.All))
        {
            if (e == null || e.IsDead) continue;
            Vector3 d = at - e.Center; d.y = 0f;
            if (d.magnitude > radius) continue;
            e.Hit(damage);
            if (IsSmall(e)) e.transform.position += d.normalized * Mathf.Min(2f, d.magnitude);
        }
        for (int i = 0; i < 14; i++)
        {
            float a = i / 14f * Mathf.PI * 2f;
            ItemFx.Burst(at + new Vector3(Mathf.Cos(a), 0.3f, Mathf.Sin(a)) * radius, 6, 0.2f, new Color(0.95f, 0.85f, 0.7f), fxMaterial, 4f, 0.4f, 0.4f);
        }
        Play(steamClip, 1.3f, 0.5f);
    }

    private IEnumerator BellRush()
    {
        PlayerStats s = PlayerStats.Instance;
        if (s == null) yield break;
        DamageNumbers.ShowText(player.transform.position + Vector3.up * 2.2f, "¡DIN DON!", Gold);
        Play(blockReadyClip, 0.7f, 1f);
        s.AddFlat(PogoStat.WaveCount, 2f);
        s.AddPercent(PogoStat.WaveDamage, 0.5f);
        s.AddPercent(PogoStat.WaveRate, 1f);
        yield return new WaitForSeconds(5f);
        s.AddFlat(PogoStat.WaveCount, -2f);
        s.AddPercent(PogoStat.WaveDamage, -0.5f);
        s.AddPercent(PogoStat.WaveRate, -1f);
    }

    private IEnumerator EyeOpen(SpitAttack spit)
    {
        int stored = spit.StoredVolleys;
        spit.StoredVolleys = 0;
        Play(explodeClip, 1.4f, 0.6f);
        for (int i = 0; i < 3 && stored > 0; i++)
        {
            int now = Mathf.CeilToInt(stored / (3f - i));
            stored -= now;
            spit.Burst(now, FlatForward());
            yield return new WaitForSeconds(0.33f);
        }
    }
}

// Proyectil que atraviesa demonios en línea recta (Suela de Chicle, Canica de Mercurio).
public class Piercer : MonoBehaviour
{
    private Vector3 dir;
    private float damage, distanceLeft;
    private int piercesLeft;
    private readonly HashSet<EnemyTracker> hit = new HashSet<EnemyTracker>();
    private Material fx;
    private Color color;

    public static void Fire(Vector3 from, Vector3 direction, float damage, int pierces, float range, Color color, Material fx)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(go.GetComponent<Collider>());
        go.transform.position = from;
        go.transform.localScale = Vector3.one * 0.45f;
        ItemFx.Paint(go, color, 1.5f);
        var p = go.AddComponent<Piercer>();
        p.dir = direction.sqrMagnitude > 0.01f ? direction.normalized : Vector3.forward;
        p.damage = damage; p.piercesLeft = pierces; p.distanceLeft = range; p.fx = fx; p.color = color;
    }

    private void Update()
    {
        float step = 22f * Time.deltaTime;
        transform.position += dir * step;
        transform.Rotate(720f * Time.deltaTime, 0f, 0f);
        distanceLeft -= step;
        foreach (EnemyTracker e in EnemyTracker.All)
        {
            if (e == null || e.IsDead || hit.Contains(e)) continue;
            if ((e.Center - transform.position).sqrMagnitude > 1.3f) continue;
            hit.Add(e);
            e.Hit(damage);
            ItemFx.Burst(e.Center, 10, 0.3f, color, fx, 4f, 0.3f, 0.4f);
            if (--piercesLeft <= 0) break;
        }
        if (distanceLeft <= 0f || piercesLeft <= 0) Destroy(gameObject);
    }
}

// Último Diente de Leche: se recoge pasando cerca en los siguientes 6 s.
public class ToothPickup : MonoBehaviour
{
    private float heal, until;
    private Material fx;
    private AudioClip clip;
    private Vector3 rest;

    public static void Spawn(Vector3 at, float heal, Material fx, AudioClip clip)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(go.GetComponent<Collider>());
        go.name = "DienteDeLeche";
        go.transform.localScale = new Vector3(0.25f, 0.35f, 0.25f);
        ItemFx.Paint(go, new Color(1f, 0.98f, 0.9f), 0.8f);
        var t = go.AddComponent<ToothPickup>();
        t.heal = heal; t.until = Time.time + 6f; t.fx = fx; t.clip = clip; t.rest = at + Vector3.up * 0.4f;
        go.transform.position = t.rest;
    }

    private void Update()
    {
        transform.position = rest + Vector3.up * Mathf.Sin(Time.time * 5f) * 0.1f;
        transform.Rotate(0f, 200f * Time.deltaTime, 0f);
        ItemEffects fx = ItemEffects.Instance;
        if (fx != null && fx.Player != null && (fx.Player.position - transform.position).sqrMagnitude < 2.5f)
        {
            PlayerVitals.Instance?.Heal(heal);
            fx.Play(clip, 1.3f, 0.8f);
            ItemFx.Burst(transform.position, 20, 0.4f, Color.white, this.fx, 5f, 0.4f, 0.5f);
            Destroy(gameObject);
        }
        else if (Time.time > until) Destroy(gameObject);
    }
}
