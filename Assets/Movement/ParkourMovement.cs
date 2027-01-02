using UnityEngine;

/// <summary>Moves a first-person character using a Unity controller. Wall jumps take priority over a paid double jump.</summary>
public sealed class ParkourMovement : IMovement
{
    readonly CharacterController body;
    readonly Camera eye;
    readonly Transform transform;
    MovementSettings settings;
    const float DashCooldown = .7f;
    /// <inheritdoc/>
    public Locomotion Motion { get; private set; }
    public float Height => transform.position.y;
    /// <inheritdoc/>
    public float Speed => Vector3.ProjectOnPlane(body.velocity, Vector3.up).magnitude;
    /// <inheritdoc/>
    public float DashReadyFraction => Mathf.Clamp01(1 - cooldown / DashCooldown);
    /// <inheritdoc/>
    public float Stamina => stamina;
    /// <inheritdoc/>
    public int Capacity => settings.capacity;
    public MovementSettings Settings
    {
        get => settings;
        set
        {
            // The pause menu can change the view while movement ticks are stopped.
            if (settings.fieldOfView != value.fieldOfView) eye.fieldOfView = value.fieldOfView;
            settings = value;
            // Keep partial recharge and never grant extra stamina by toggling capacity.
            stamina = Mathf.Min(stamina, Capacity);
        }
    }

    Vector3 spawn, velocity, pendingImpulse;

    public void AddImpulse(Vector3 impulse) => pendingImpulse += impulse;
    float boostTime;

    public void Launch(Vector3 landing, float clearance)
    {
        Vector3 delta = landing - transform.position;
        float gravity = settings.gravity;
        if (gravity <= 0 || boostTime > 0) return;
        float peak = Mathf.Max(delta.y, 0) + Mathf.Max(.5f, clearance);
        vertical = Mathf.Sqrt(2 * gravity * peak);
        float flight = vertical / gravity + Mathf.Sqrt(2 * (peak - delta.y) / gravity);
        velocity = Vector3.ProjectOnPlane(delta, Vector3.up) / flight;
        // Clear the opening even when entering sideways or mid-dash.
        // Give control back just before landing.
        boostTime = Mathf.Max(vertical / gravity, flight - .28f);
        dash = grace = buffer = landingCarry = wallLock = 0;
        pendingImpulse = Vector3.zero;
        sliding = false;
    }

    float bank;
    float pitch, vertical, dash, cooldown, grace, buffer;
    bool sliding;
    float landingCarry;
    float stamina, rechargeDelay, wallLock;
    bool usedDouble;

    /// <summary>Binds the controller and camera, records the current spawn position and starts with full stamina.</summary>
    public ParkourMovement(CharacterController body, Camera eye, MovementSettings settings)
    {
        this.body = body;
        this.eye = eye;
        Settings = settings;
        transform = body.transform;
        spawn = transform.position;
        stamina = Capacity;
    }

    /// <inheritdoc/>
    public void Respawn()
    {
        body.enabled=false;
        transform.SetPositionAndRotation(spawn,Quaternion.identity);
        body.enabled=true;
        velocity=pendingImpulse=Vector3.zero;
        Motion=default;
        bank=0;
        vertical=pitch=dash=cooldown=buffer=grace=0;
        boostTime=0;
        sliding=false;
        landingCarry=0;
        usedDouble=false;
        stamina=Capacity;
        wallLock=rechargeDelay=0;
    }

    /// <summary>Consumes one full stamina point and delays regeneration.</summary>
    /// <returns>False if fewer than one point remains. A failed attempt leaves the recharge timer unchanged.</returns>
    bool Spend()
    {
        if(stamina<1) return false;
        stamina-=1;
        rechargeDelay=.55f;
        return true;
    }

    /// <summary>Finds the nearest nearly vertical surface beside the controller.</summary>
    /// <param name="normal">Horizontal push-off direction, or zero when no wall is in reach.</param>
    /// <returns>True when a wall jump has a valid surface.</returns>
    bool Wall(out Vector3 normal)
    {
        normal=Vector3.zero;
        Vector3 center=transform.TransformPoint(body.center);
        float reach=body.radius+.22f;
        foreach(var other in Physics.OverlapSphere(center,reach,~0,QueryTriggerInteraction.Ignore))
        {
            if(other==body) continue;
            Vector3 offset=center-other.ClosestPoint(center);
            if(offset.magnitude>reach || offset.sqrMagnitude<.0001f || Mathf.Abs(offset.normalized.y)>.15f) continue;
            normal=Vector3.ProjectOnPlane(offset,Vector3.up).normalized;
            reach=offset.magnitude;
        }
        return normal!=Vector3.zero;
    }

    /// <inheritdoc/>
    /// <remarks>Ground dashes and wall jumps are free. Air dashes and double jumps each cost one stamina point. Landing restores the double jump.</remarks>
    public void Tick(PlayerInput input, float dt)
    {
        transform.Rotate(0,input.Look.x*settings.sensitivity,0);
        float oldPitch=pitch;
        pitch=Mathf.Clamp(pitch-input.Look.y*settings.sensitivity,-88,88);
        Vector3 wish=(transform.forward*input.Move.y+transform.right*input.Move.x).normalized;
        Vector3 aim=wish==Vector3.zero?transform.forward:wish;
        bool ground=body.isGrounded;
        if(ground) usedDouble=false;
        wallLock-=dt;
        rechargeDelay-=dt;
        if(rechargeDelay<=0) stamina=Mathf.Min(settings.capacity,stamina+dt/settings.secondsPerPoint);
        grace=ground?.1f:grace-dt;
        buffer = input.Jump || (ground && input.JumpHeld) ? .12f : buffer - dt;
        cooldown-=dt;
        dash-=dt;
        bool boosting=boostTime>0;
        if(!boosting && input.Dash&&cooldown<=0 && (ground || Spend()))
        {
            velocity=aim*settings.dashSpeed;
            landingCarry=0;
            vertical=ground?-2:0;
            dash=.14f;
            cooldown=DashCooldown;
        }
        bool slide=!boosting && ground && input.Slide && dash<=0;
        bool fromSlide = slide || sliding;
        if(slide && !sliding && landingCarry<=0) velocity=aim*Mathf.Max(23,velocity.magnitude);
        sliding=slide;
        if(boosting)
        {
            boostTime-=dt;
            grace=buffer=0;
        }
        else if(dash<=0)
        {
            // Skip ground friction on takeoff to carry strafe speed across consecutive hops.
            bool takingOff = ground && buffer > 0;
            if(takingOff && fromSlide)
                landingCarry = .3f;
            else if(slide && !takingOff)
                velocity = Vector3.MoveTowards(velocity, aim * settings.speed, 2f * dt);
            else if(ground || wallLock<=0)
                velocity = StrafeMotor.Step(velocity, wish, ground && !takingOff, settings, dt, landingCarry > 0);
            // Count only contact time, so a long jump still gets a soft landing.
            if(ground && !takingOff)
                landingCarry = Mathf.Max(0, landingCarry - dt);
            else if(takingOff && !fromSlide)
                landingCarry = 0;
            vertical=ground?-3:vertical-settings.gravity*dt;
            if(buffer>0)
            {
                bool jump=grace>0;
                if(!jump && wallLock<=0 && Wall(out var normal))
                {
                    velocity=Vector3.ProjectOnPlane(velocity,normal)+normal*settings.wallPush;
                    landingCarry=0;
                    wallLock=.14f;
                    jump=true;
                }
                else if(!jump && !usedDouble && Spend())
                {
                    usedDouble=jump=true;
                }
                if(jump)
                {
                    vertical=settings.jumpSpeed;
                    buffer=grace=0;
                }
            }
        }
        // Apply after ground snap and dash so a floor blast can launch the player.
        velocity+=Vector3.ProjectOnPlane(pendingImpulse,Vector3.up);
        if(ground && pendingImpulse.y>0) vertical=Mathf.Max(0,vertical);
        vertical+=pendingImpulse.y;
        pendingImpulse=Vector3.zero;
        // Integrate at mid-step so the boost clears the lip at low frame rates.
        float stepSpeed=boosting ? vertical-settings.gravity*dt*.5f : vertical;
        if(boosting) vertical-=settings.gravity*dt;
        var hit=body.Move((velocity+Vector3.up*stepSpeed)*dt);
        if((hit & (CollisionFlags.Above | CollisionFlags.Below))!=0) boostTime=0;
        if((hit & CollisionFlags.Above)!=0) vertical=Mathf.Min(0,vertical);
        bool grounded=(hit & CollisionFlags.Below)!=0;
        Vector3 local=transform.InverseTransformDirection(body.velocity);
        Motion=new Locomotion {
            LocalVelocity=local, Grounded=grounded, Sliding=slide && grounded, Dashing=dash>0,
            LookDelta=new Vector2(input.Look.x*settings.sensitivity,pitch-oldPitch)
        };

        // Roll around the aiming axis. Never feed visual offsets into movement or aim.
        float lean=-Mathf.Clamp(local.x/18f,-1,1)*(dash>0 ? 3.4f : 1.55f);
        bank=Mathf.Lerp(bank,lean,1-Mathf.Exp(-14*dt));
        eye.transform.localRotation=Quaternion.Euler(pitch,0,bank);
        float height=Motion.Sliding ? .83f : 1.62f;
        eye.transform.localPosition=Vector3.Lerp(eye.transform.localPosition,Vector3.up*height,1-Mathf.Exp(-18*dt));
        float targetFov = settings.fieldOfView + (dash > 0 ? 14f : 0f);
        eye.fieldOfView=Mathf.Lerp(eye.fieldOfView,targetFov,1-Mathf.Exp(-14*dt));
    }
    /// <inheritdoc/>
    /// <remarks>Removes motion into a wall while retaining velocity along it.</remarks>
    public void OnContact(Vector3 normal)
    {
        if(Mathf.Abs(normal.y)<.1f && Vector3.Dot(velocity,normal)<0)
            velocity=Vector3.ProjectOnPlane(velocity,normal);
    }
}
