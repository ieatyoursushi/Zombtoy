"""Generate short mono game effects. Run from the checkout root with Python 3."""
from pathlib import Path
from math import sin, pi, exp, tanh
from random import Random
from array import array
import wave

rate = 44100
out = Path("Assets/Audio/Arena")
rng = Random(770)

def strike(t, start, decay, frequency, bend=0):
    x = t - start
    if x < 0:
        return 0
    return exp(-decay*x) * sin(2*pi*(frequency*x + bend*x*x))

def render(name, duration, effect):
    data = array('h')
    low = prev = 0.
    for i in range(int(rate*duration)):
        t = i/rate
        noise = rng.uniform(-1, 1)
        low += .045*(noise-low)
        value = effect(t, noise-prev, low)
        prev = noise
        data.append(int(24000*tanh(value)*min(1,t*3000,(duration-t)*80)))
    with wave.open(str(out/(name+'.wav')), 'wb') as f:
        f.setparams((1,2,rate,len(data),'NONE',''))
        f.writeframes(data.tobytes())

sparks = [(rng.uniform(0,.29),rng.uniform(.14,1)) for _ in range(42)]
def arc(t,h,l):
    crack = sum(a*exp(-480*(t-x)) for x,a in sparks if x<t<x+.02)
    jolt = sum(exp(-28*(t-x)) for x in (0,.069,.14,.208) if x<t)
    return h*(.61*crack+.24*jolt) + 3.8*l*jolt + .45*strike(t,0,9,113,-78) + .13*jolt*sin(2*pi*2130*t+7*l)

def blink(t,h,l):
    air = exp(-((t-.083)/.054)**2)
    return air*(2.7*l+.075*h+.23*sin(2*pi*(380*t+4400*t*t))) + .8*strike(t,.106,18,176,-315) + .3*strike(t,.104,12,2030,-80) + .11*strike(t,.172,11,2010,-80)+.07*strike(t,.235,11,2030,-80)

def bottle(t,h,l):
    return 3*l*exp(-17*t)+sum(.48*strike(t,x,27,f,1700) for x,f in [(0,430),(.065,670),(.12,1020)])+.18*strike(t,.12,11,3100)

def click(t,h,l):
    return .48*h*exp(-230*t) + .55*strike(t,0,75,1280,-5200)+.46*strike(t,.009,68,307)

def latch(t,h,l):
    return .67*click(t,h,l)+2.4*l*exp(-((t-.045)/.022)**2)+.87*strike(t,.078,32,197,-252)+.27*strike(t,.079,39,2160)+.3*h*exp(-abs(t-.078)*195)

def draw(t,h,l):
    return exp(-((t-.059)/.044)**2)*(3*l+.16*h)+.27*strike(t,.044,11,3214,-475)+.18*strike(t,.052,13,4182,-302)

render('Arc', .58, arc)
render('Blink', .57, blink)
render('Bottle', .46, bottle)
render('Select', .085, click)
render('Latch', .265, latch)
render('Unsheathe', .395, draw)
