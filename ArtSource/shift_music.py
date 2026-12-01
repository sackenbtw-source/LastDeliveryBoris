"""Render the original night-shift instrumental as a seamless stereo loop."""
from pathlib import Path
import wave
import numpy as np

rate = 32000
beat = 60 / 76
chords = [
    (50, 57, 62, 65), (46, 53, 57, 62), (53, 60, 64, 69), (48, 55, 62, 64),
    (50, 57, 60, 65), (43, 53, 58, 62), (46, 53, 62, 65), (45, 52, 59, 64),
    (50, 57, 62, 65), (46, 53, 60, 65), (53, 57, 60, 64), (48, 55, 60, 64),
    (43, 53, 58, 62), (46, 53, 57, 62), (45, 52, 61, 64), (50, 57, 60, 65),
]
track = np.zeros((round(len(chords) * 4 * beat * rate), 2))
def note(start, midi, seconds, gain, pan, reed=False):
    t = np.arange(round(seconds * rate)) / rate
    phase = 2*np.pi*440*2**((midi-69)/12)*t
    if reed:
        angle = phase + .10*np.sin(2*np.pi*4.4*t)
        tone = np.sin(angle) + .21*np.sin(2*angle) + .065*np.sin(3*angle)
        envelope = (1-np.exp(-6*t)) * np.minimum(1, (seconds-t)/.52)**2
    else:
        tone = np.sin(phase) + .44*np.sin(2*phase)*np.exp(-2*t) + .23*np.sin(3.003*phase)*np.exp(-4*t)
        envelope = (1-np.exp(-160*t)) * np.exp(-2.2*t) * np.minimum(1, (seconds-t)/.1)
    sample = gain*tone*envelope
    indices = (round(start*beat*rate)+np.arange(len(t))) % len(track)
    track[indices] += sample[:,None] * np.sqrt([1-pan,pan])

melody = {0: [(1.5,69,1.35),(3.25,67,.7)], 1: [(0,65,2.4)], 3: [(1,64,1.2),(2.5,62,1.2)],
          4: [(0,65,1.4),(2,69,1.7)], 5: [(1,70,2)], 7: [(0,67,1.5),(2,64,1.4)],
          8: [(1,69,1.3),(2.5,72,1.3)], 9: [(0,70,2.5)], 11: [(0,67,2),(2.5,64,1)],
          12: [(1,65,1.4),(3,62,.85)], 13: [(0,65,2)], 14: [(1,64,1.6),(3,61,.8)], 15: [(0,62,2.5)]}
for bar, chord in enumerate(chords):
    origin = 4*bar
    note(origin,chord[0]-12,2.6,.18,.50)
    for when, voice, level in [(0,0,.24),(.54,1,.13),(1.05,2,.19),(1.57,3,.12),(2.04,1,.18),(2.57,2,.12),(3.08,3,.15)]:
        note(origin+when,chord[voice],2.65,level,.31)
    for when,pitch,duration in melody.get(bar,[]):
        note(origin+when,pitch,duration*beat,.14,.64,True)
dry = track.copy()
for delay, gain in [(.067,.13),(.141,.08),(.226,.045)]:
    track += np.roll(dry[:,::-1],round(delay*rate),axis=0)*gain
track *= .73/np.abs(track).max()
out = Path(__file__).resolve().parents[1]/'LastDeliveryBoris/Assets/Resources/Audio/NightShift.wav'
out.parent.mkdir(parents=True,exist_ok=True)
with wave.open(str(out),'wb') as audio:
    audio.setparams((2,2,rate,0,'NONE',''))
    audio.writeframes((track*32767).astype('<i2').tobytes())
