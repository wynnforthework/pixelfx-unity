using System;
using UnityEngine;

namespace PixelFx
{
    internal sealed class IceLanceThrowTimeline : ProjectileTimeline
    {
        internal const float ThrowTime = 0.8f, Speed = 400f / 32;
        internal const int StartX = 34, EndX = 170, Height = 24;
        internal const float Distance = (EndX - StartX) / 32f;
        internal static readonly Vector3 LaunchOffset = new Vector3(StartX, Height) / 32;
        internal static readonly Vector3 EndOffset = new Vector3(EndX, Height) / 32;
        internal readonly int ReleaseStep, ImpactStep;
        private readonly PixelFxActorBinding caster;
        private readonly Vector3 hand, landing, endOffset;
        private readonly Vector3? explicitLaunch;
        private readonly float facing;
        private readonly double release, travel;
        private Vector3 start, end;
        private float angle;
        private bool launched;

        internal IceLanceThrowTimeline(PixelFxContext context, PixelFxSettings settings, Vector2 direction,
            float facing, PixelFxActorBinding caster)
        {
            this.caster = caster;
            this.facing = facing;
            CastOrigin = caster.PositionOr(context.Position, PixelFxLayer.Lower);
            hand = new Vector3(direction.x < 0 ? -LaunchOffset.x : LaunchOffset.x, LaunchOffset.y) * settings.scale;
            endOffset = EndOffset * settings.scale;
            explicitLaunch = context.LaunchPoint;
            var launch = explicitLaunch ?? CastOrigin + hand;
            landing = context.LandingPoint ?? launch + (Vector3)direction * Distance;
            Hits = SnapshotHits(context, landing);
            CastTime = PixelFxTimeline.Limit(settings.castDuration, 0, 4, ThrowTime);
            release = CastTime == ThrowTime ? 0.8 : CastTime;
            travel = Vector3.Distance(launch, landing) / (double)settings.flightSpeed;
            FlightTime = (float)travel;
            // The accumulated chain clock is still below 0.8 at tick 96.
            ReleaseStep = CastTime == ThrowTime ? 97 : Mathf.CeilToInt(CastTime * 120);
            ImpactStep = Math.Max(ReleaseStep, Mathf.CeilToInt((CastTime + FlightTime) * 120));
        }

        internal double Progress(double time) => travel > 0 ? Math.Min(1, Math.Max(0, (time - release) / travel)) : 1;

        private Vector3 Feet => caster.Follow ? caster.PositionOr(CastOrigin, PixelFxLayer.Lower) : CastOrigin;

        internal override bool Sample(int index, out PixelFxStage stage, ref float localTime,
            ref Vector3 position, out float rotation, out float strength)
        {
            // Keep the parent clock for the surface. Quantizing each child separately loses a frame.
            int frame = Mathf.FloorToInt(localTime * 30 + 0.0001f);
            rotation = 0;
            strength = 1;
            if (frame * 4 < ReleaseStep)
            {
                stage = PixelFxStage.Cast;
                position = Feet;
                return index == 0 && frame * 4 >= IceLanceThrowEffect.ChargeStep;
            }
            if (frame * 4 < ImpactStep)
            {
                stage = PixelFxStage.Flight;
                if (!launched)
                {
                    launched = true;
                    var launch = explicitLaunch ?? Feet + hand;
                    Vector2 delta = landing - launch;
                    angle = delta.sqrMagnitude > 0 ? Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg : facing;
                    var turn = Quaternion.Euler(0, 0, angle);
                    // The painter moves the tip across the reference canvas. Apply only the
                    // difference between that path and the caller's actual throw.
                    start = launch - turn * new Vector3(Mathf.Abs(hand.x), hand.y);
                    end = landing - turn * endOffset;
                }
                rotation = angle;
                position = Vector3.Lerp(start, end, (float)Progress(frame / 30.0));
                return index == 0;
            }
            stage = PixelFxStage.Impact;
            if (index >= Hits.Length) return false;
            var hit = Hits[index];
            position = (hit.Binding.Follow ? hit.Binding.PositionOr(hit.Position) : hit.Position) - endOffset;
            strength = PixelFxTimeline.Limit(hit.Strength, 0, 1, 0);
            return strength > 0;
        }
    }
}
