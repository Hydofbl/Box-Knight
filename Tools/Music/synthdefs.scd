defs = [
    SynthDef(\pluck, { |freq = 440, amp = 0.2, pan = 0, dec = 1.5, bright = 3000, send = 0.25|
        var exc, sig, body;
        exc = PinkNoise.ar * EnvGen.ar(Env.perc(0.001, 0.015));
        sig = Pluck.ar(exc, 1, 0.05, freq.reciprocal, dec, 0.12);
        body = BPF.ar(sig, 240, 1.2) * 0.6;
        sig = LPF.ar(sig + body, bright) + (HPF.ar(exc, 2500) * 0.03);
        sig = LeakDC.ar(sig) * EnvGen.ar(Env.linen(0, dec, 0.1), doneAction: 2) * amp;
        sig = Pan2.ar(sig, pan);
        Out.ar(0, sig);
        Out.ar(16, sig * send);
    }),
    SynthDef(\bass, { |freq = 55, amp = 0.3, dur = 1|
        var env, sig;
        env = EnvGen.ar(Env.perc(0.006, dur * 1.3 + 0.1, 1, -3), doneAction: 2);
        sig = (SinOsc.ar(freq) * 0.5) + (LFTri.ar(freq * 2) * 0.45) + (SinOsc.ar(freq * 3) * 0.15);
        sig = HPF.ar(LPF.ar((sig * 1.5).tanh, 1400), 45) * env * amp;
        Out.ar(0, sig ! 2);
        Out.ar(16, (sig * 0.06) ! 2);
    }),
    SynthDef(\flute, { |freq = 440, amp = 0.12, dur = 1, pan = 0, send = 0.35|
        var vibAmt, f, env, sig;
        vibAmt = EnvGen.kr(Env([0, 0, 1], [0.25, 0.35]));
        f = freq * (1 + (SinOsc.kr(5.1) * 0.0045 * vibAmt));
        env = EnvGen.ar(Env([0, 1, 0.85, 0], [0.07, dur, 0.3], [2, 0, -3]), doneAction: 2);
        sig = SinOsc.ar(f) + (SinOsc.ar(f * 2) * 0.12) + (SinOsc.ar(f * 3) * 0.04);
        sig = sig + (BPF.ar(WhiteNoise.ar, f * 2, 0.5) * 0.05);
        sig = LPF.ar(sig, 3600) * env * amp;
        sig = Pan2.ar(sig, pan);
        Out.ar(0, sig);
        Out.ar(16, sig * send);
    }),
    SynthDef(\pad, { |freq = 220, amp = 0.03, dur = 2, pan = 0|
        var env, sig;
        env = EnvGen.ar(Env([0, 1, 1, 0], [dur * 0.35, dur * 0.4, dur * 0.65], \sin), doneAction: 2);
        sig = Mix(VarSaw.ar(freq * [1, 1.004, 0.996], 0, 0.35));
        sig = LPF.ar(sig, 850) * env * amp;
        sig = Pan2.ar(sig, pan);
        Out.ar(0, sig);
        Out.ar(16, sig * 0.5);
    }),
    SynthDef(\drum, { |amp = 0.35|
        var env, pitch, sig, slap;
        env = EnvGen.ar(Env.perc(0.002, 0.32, 1, -5), doneAction: 2);
        pitch = 85 * (1 + (EnvGen.ar(Env.perc(0, 0.05)) * 0.9));
        sig = SinOsc.ar(pitch) * env;
        slap = BPF.ar(PinkNoise.ar, 900, 0.8) * EnvGen.ar(Env.perc(0.001, 0.035)) * 0.35;
        sig = HPF.ar(sig * 0.6 + slap, 40) * amp;
        Out.ar(0, sig ! 2);
        Out.ar(16, (sig * 0.15) ! 2);
    }),
    SynthDef(\shaker, { |amp = 0.05, pan = 0.4, len = 0.05|
        var env, sig;
        env = EnvGen.ar(Env.perc(0.01, len, 1, -6), doneAction: 2);
        sig = BPF.ar(WhiteNoise.ar, 7500, 0.6) * env * amp;
        sig = Pan2.ar(sig, pan);
        Out.ar(0, sig);
        Out.ar(16, sig * 0.2);
    }),
    SynthDef(\verb, {
        var in, sig;
        in = In.ar(16, 2);
        sig = FreeVerb2.ar(in[0], in[1], 1, 0.82, 0.55);
        sig = HPF.ar(sig, 180);
        Out.ar(0, sig);
    })
];
