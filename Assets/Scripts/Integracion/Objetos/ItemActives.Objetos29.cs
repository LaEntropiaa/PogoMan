using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Activas de la segunda tanda: Clavo de Regreso, Último Piso, Freno de Mano y Fotografía Velada.
public partial class ItemActives
{
    private Vector3 clavoPos, clavoVel;
    private float clavoUntil;

    private void Press29(Slot s)
    {
        Rigidbody body = fx.Pogo.GetComponent<Rigidbody>();
        bool grounded = PogoBridge.IsGrounded(fx.Pogo);
        switch (s.item.id)
        {
            case ItemEffects.Clavo:
                if (Time.time > clavoUntil)
                {
                    // Primera pulsación: marca el punto y el impulso.
                    clavoPos = fx.Player.position;
                    clavoVel = body != null ? body.linearVelocity : Vector3.zero;
                    clavoUntil = Time.time + 4f;
                    s.activeLeft = s.activeTotal = 4f;
                    ItemFx.Burst(clavoPos, 24, 0.5f, new Color(0.8f, 0.8f, 0.9f), fx.FxMaterial, 2f, 0.6f, 0.5f);
                    Play(readyClip, 0.8f, 0.7f);
                }
                else
                {
                    // Segunda: de regreso con el mismo impulso.
                    ItemFx.Burst(fx.Player.position, 24, 0.5f, new Color(0.8f, 0.8f, 0.9f), fx.FxMaterial, 6f, 0.4f, 0.5f);
                    fx.Pogo.transform.position = clavoPos;
                    if (body != null) { body.position = clavoPos; body.linearVelocity = clavoVel; }
                    clavoUntil = 0f;
                    s.activeLeft = 0f;
                    ItemFx.Burst(clavoPos, 30, 0.6f, new Color(0.9f, 0.9f, 1f), fx.FxMaterial, 6f, 0.4f, 0.5f);
                    Play(readyClip, 1.3f, 0.9f);
                    Cool(s, 16f);
                }
                break;

            case ItemEffects.UltimoPiso:
                if (grounded) { Deny(s); return; }
                // Botón flotante bajo los pies: rebotas y él cae aplastando.
                if (body != null) body.linearVelocity = new Vector3(body.linearVelocity.x, 11f, body.linearVelocity.z);
                StartCoroutine(FallingButton(ItemEffects.GroundAt(fx.Player.position), fx.PogoDamage * 1.5f));
                Cool(s, 10f);
                break;

            case ItemEffects.Freno:
                if (grounded) { Deny(s); return; }
                StartCoroutine(HandBrake(s, body));
                Cool(s, 10f);
                break;

            case ItemEffects.Fotografia:
                Photo(fx.PogoDamage * (1.2f + 0.4f * (fx.Count(ItemEffects.Fotografia) - 1)));
                Cool(s, 20f);
                break;

            default:
                Deny(s);
                break;
        }
    }

    private IEnumerator FallingButton(Vector3 ground, float damage)
    {
        ItemFx.Burst(fx.Player.position - Vector3.up * 0.6f, 20, 0.5f, new Color(1f, 0.3f, 0.3f), fx.FxMaterial, 2f, 0.4f, 0.5f);
        yield return new WaitForSeconds(0.35f);
        fx.Explode(ground, 2.8f, damage, new Color(1f, 0.35f, 0.3f));
    }

    private IEnumerator HandBrake(Slot s, Rigidbody body)
    {
        if (body == null) yield break;
        float until = Time.time + 0.6f;
        s.activeLeft = s.activeTotal = 0.6f;
        Play(readyClip, 0.6f, 0.8f);
        while (Time.time < until && !PogoBridge.IsDead(fx.Pogo))
        {
            body.linearVelocity = Vector3.zero;   // suspendido en el aire
            yield return new WaitForFixedUpdate();
        }
        Camera cam = Camera.main;
        Vector3 dir = cam != null ? cam.transform.forward : fx.Player.forward;
        dir.y = Mathf.Max(dir.y, 0.15f);
        body.linearVelocity = dir.normalized * 18f;
        ItemFx.Burst(fx.Player.position, 30, 0.5f, new Color(1f, 0.85f, 0.4f), fx.FxMaterial, 8f, 0.3f, 0.4f);
    }

    private void Photo(float damage)
    {
        Vector3 from = fx.Player.position;
        Camera cam = Camera.main;
        Vector3 fwd = cam != null ? cam.transform.forward : fx.Player.forward;
        fwd.y = 0f; fwd.Normalize();
        foreach (EnemyTracker e in new List<EnemyTracker>(EnemyTracker.All))
        {
            if (e == null || e.IsDead) continue;
            Vector3 d = e.Center - from; d.y = 0f;
            if (d.magnitude > 12f || Vector3.Dot(d.normalized, fwd) < 0.5f) continue;
            e.Hit(damage);
            ItemFx.Burst(e.Center, 12, 0.4f, Color.white, fx.FxMaterial, 3f, 0.3f, 0.5f);
        }
        ItemFx.Burst(from + fwd * 2f + Vector3.up, 60, 1.5f, Color.white, fx.FxMaterial, 10f, 0.2f, 0.3f);
        Play(readyClip, 2f, 1f);
    }
}
