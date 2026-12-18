using System;
using UnityEngine;

namespace PixelFx
{
    internal sealed class ArrowShotTimeline : ProjectileTimeline
    {
        internal const float DrawTime = 0.56f, Speed = 625f / 32, Tail = 1.1f;
        internal const int StartX = 30, EndX = 180, Height = 28;
        internal const float Distance = (EndX - StartX) / 32f;
        internal static readonly Vector3 LaunchOffset = new Vector3(StartX, Height) / 32;
        internal static readonly Vector3 EndOffset = new Vector3(EndX, Height) / 32;
        internal readonly int ReleaseStep, ImpactStep;
        private readonly Vector3 flightStart, flightEnd, endOffset;
        private readonly float angle;
        private readonly double release, travelSeconds;

        internal ArrowShotTimeline(PixelFxContext context, PixelFxSettings settings, Vector2 direction,
            float facing, PixelFxActorBinding caster)
        {
            CastOrigin = caster.PositionOr(context.Position, PixelFxLayer.Lower);
            var bow = (Vector3)direction * LaunchOffset.x + Vector3.up * LaunchOffset.y;
            var launch = context.LaunchPoint ?? CastOrigin + bow * settings.scale;
            var landing = context.LandingPoint ?? launch + (Vector3)direction * Distance;
            Vector2 travel = landing - launch;
            angle = travel.sqrMagnitude > 0 ? Mathf.Atan2(travel.y, travel.x) * Mathf.Rad2Deg : facing;
            endOffset = Quaternion.Euler(0, 0, angle) * (EndOffset * settings.scale);
            flightStart = launch - Quaternion.Euler(0, 0, angle) * (LaunchOffset * settings.scale);
            flightEnd = landing - endOffset;
            Hits = SnapshotHits(context, landing);
            CastTime = PixelFxTimeline.Limit(settings.castDuration, 0, 4, DrawTime);
            // Preserve the JS decimal cue and unrounded flight duration. A float ratio
            // pushes the reference tip across the half-pixel boundary at 0.7 s.
            release = CastTime == DrawTime ? 0.56 : CastTime;
            travelSeconds = Vector3.Distance(launch, landing) / (double)settings.flightSpeed;
            FlightTime = (float)travelSeconds;

            // chain.js creates each child at age zero. The reference clock is just below
            // 0.8 at step 96, so the arrow owns the arrival frame and the spark begins at 97.
            ReleaseStep = Mathf.CeilToInt(CastTime * 120);
            ImpactStep = FlightTime == 0 ? ReleaseStep : Mathf.FloorToInt((CastTime + FlightTime) * 120) + 1;
        }

        internal double Progress(double time) => FlightTime > 0 ? Math.Min(1, Math.Max(0, (time - release) / travelSeconds)) : 1;

        internal override bool Sample(int index, out PixelFxStage stage, ref float localTime,
            ref Vector3 position, out float rotation, out float strength)
        {
            rotation = angle;
            strength = 1;
            stage = PixelFxStage.Cast;
            // The draw pose belongs to the game. Keep the move clock for both children so
            // the surface quantizes the parent just once, including on a backwards seek.
            if (localTime < CastTime) return false;
            int frame = Mathf.FloorToInt(localTime * 30 + 0.0001f);
            if (FlightTime > 0 && frame * 4 < ImpactStep)
            {
                stage = PixelFxStage.Flight;
                // The tip moves across the original canvas. Translate only the difference
                // between that reference path and the caller's world-space path.
                position = Vector3.Lerp(flightStart, flightEnd, (float)Progress(frame / 30.0));
                return index == 0;
            }
            stage = PixelFxStage.Impact;
            if (index >= Hits.Length || frame * 4 >= ImpactStep + HitSparkEffect.Duration * 120) return false;
            var hit = Hits[index];
            position = (hit.Binding.Follow ? hit.Binding.PositionOr(hit.Position) : hit.Position) - endOffset;
            strength = PixelFxTimeline.Limit(hit.Strength, 0, 1, 0);
            return strength > 0;
        }
    }
}
