using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Keeps the plaza fountain moving. The fountain itself is static geometry built
/// by <see cref="CampusWorld"/>; this component only animates the water parts it
/// finds by name, so the basin, pedestal and bowl stay perfectly still while the
/// curtains fall, the jet bobs and the splash rings breathe.
///
/// Everything is procedural: no particles, no shaders, no second material. The
/// fountain has to read as running water in a recorded gameplay video, and slow
/// geometry motion is visible at camera distance where a thin scrolling texture
/// would not be.
/// </summary>
public sealed class FountainWater : MonoBehaviour
{
    private const string CurtainPrefix = "Water Curtain ";
    private const string RingPrefix = "Splash Ring";
    private const string CollarName = "Splash Collar";
    private const string JetName = "Jet";
    private const string CrownName = "Jet Crown";
    private const string BasinName = "Basin Water";
    private const string BowlName = "Bowl Water";

    /// <summary>One animated piece and the state it returns to every frame.</summary>
    private sealed class Piece
    {
        public Transform Transform;
        public Vector3 Origin;
        public Vector3 Scale;
        public float Phase;
        public float Rate;
        public float Amount;
    }

    private readonly List<Piece> curtains = new List<Piece>();
    private readonly List<Piece> rings = new List<Piece>();
    private readonly List<Piece> jets = new List<Piece>();
    private readonly List<Piece> discs = new List<Piece>();
    private float time;

    private void Awake()
    {
        var all = GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            string n = t.name;

            if (n.StartsWith(CurtainPrefix))
            {
                // Stagger every curtain so ten panels do not pulse in lockstep,
                // which reads as one breathing box instead of falling water.
                curtains.Add(Make(t, i * 0.62f, 6.5f, 0.09f));
            }
            else if (n.StartsWith(RingPrefix) || n == CollarName)
            {
                rings.Add(Make(t, i * 1.7f, 1.15f, 0.035f));
            }
            else if (n == JetName || n == CrownName)
            {
                jets.Add(Make(t, n == JetName ? 0f : 1.1f, 3.1f, 0.035f));
            }
            else if (n == BasinName || n == BowlName)
            {
                discs.Add(Make(t, n == BasinName ? 0f : 2.2f, 1.6f, 0.004f));
            }
        }
    }

    private static Piece Make(Transform source, float phase, float rate, float amount)
    {
        return new Piece
        {
            Transform = source,
            Origin = source.localPosition,
            Scale = source.localScale,
            Phase = phase,
            Rate = rate,
            Amount = amount,
        };
    }

    private void Update()
    {
        // A paused game freezes Time.deltaTime, so the water stops with the world
        // instead of running behind the pause card.
        time += Time.deltaTime;
        if (time <= 0f)
            return;

        for (int i = 0; i < curtains.Count; i++)
            AnimateCurtain(curtains[i]);

        for (int i = 0; i < rings.Count; i++)
            AnimateRing(rings[i]);

        for (int i = 0; i < jets.Count; i++)
            AnimateJet(jets[i]);

        for (int i = 0; i < discs.Count; i++)
            AnimateDisc(discs[i]);
    }

    /// <summary>
    /// The fall itself: the panel stretches and drops, then snaps back a little.
    /// Stretching downward from a fixed top is what sells gravity; a plain bob
    /// reads as the whole sheet floating up and down.
    /// </summary>
    private void AnimateCurtain(Piece piece)
    {
        float wave = Mathf.Sin(time * piece.Rate + piece.Phase);

        // Negative stretch means the sheet briefly lets go of the bowl and
        // reattaches, which is exactly the broken-up look of falling water.
        float stretch = 1f + wave * piece.Amount;
        Vector3 scale = piece.Scale;
        scale.y = piece.Scale.y * stretch;
        piece.Transform.localScale = scale;

        // Keep the top edge pinned: the extra length hangs downward from the bowl.
        float lengthDelta = piece.Scale.y * (stretch - 1f);
        piece.Transform.localPosition = piece.Origin + new Vector3(0f, -lengthDelta * 0.5f, 0f);
    }

    private void AnimateRing(Piece piece)
    {
        float wave = Mathf.Sin(time * piece.Rate + piece.Phase);
        float scale = 1f + wave * piece.Amount;

        piece.Transform.localScale = new Vector3(
            piece.Scale.x * scale,
            piece.Scale.y,
            piece.Scale.z * scale);

        // A ripple sitting exactly on the water surface z-fights it, so the ring
        // lifts a hair as it spreads and settles back as it shrinks.
        piece.Transform.localPosition = piece.Origin + new Vector3(0f, wave * 0.002f, 0f);
    }

    private void AnimateJet(Piece piece)
    {
        float wave = Mathf.Sin(time * piece.Rate + piece.Phase);
        piece.Transform.localPosition = piece.Origin + new Vector3(0f, wave * piece.Amount, 0f);

        float breathe = 1f + wave * 0.10f;
        piece.Transform.localScale = new Vector3(
            piece.Scale.x * breathe,
            piece.Scale.y,
            piece.Scale.z * breathe);
    }

    private void AnimateDisc(Piece piece)
    {
        float wave = Mathf.Sin(time * piece.Rate + piece.Phase);
        piece.Transform.localPosition = piece.Origin + new Vector3(0f, wave * piece.Amount, 0f);
    }
}
