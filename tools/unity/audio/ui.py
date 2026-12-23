"""Interface, avisos de partida e marcadores de acerto."""
from dsp import *

SOFT = ((1, 1.0), (2, .25), (3, .08))


def seq(notes, d, sec):
    """Notas (segundo, Hz) com o mesmo timbre."""
    return fade(mix(*[(tone(sec - at, hz, .006, d, SOFT), at, 1) for at, hz in notes]), .001, .05)


def build(emit):
    ken = lambda nme: peak(load(f'kenney/{nme}'))
    emit('UI/hover', [ken(f'rollover{i}') for i in (1, 2, 3)], -36)
    emit('UI/click', [ken(f'click{i}') for i in (1, 2, 3)], -28)
    emit('UI/buy', [mix((ken('handleCoins'), 0, .5), (seq(((0, 587.33), (.07, 880)), .12, .45), .02, .5))], -23)
    emit('UI/deny', [seq(((0, 196), (.09, 174.6)), .08, .32)], -25, 'síntese própria')
    emit('UI/alert', [seq(((0, 740), (.07, 698), (.18, 740), (.25, 698)), .07, .5)], -23, 'síntese própria')
    emit('UI/objective', [seq(((0, 392), (.12, 523.25), (.24, 659.25)), .28, 1.2)], -22, 'síntese própria')
    emit('UI/win', [seq(((0, 392), (.16, 523.25), (.32, 659.25), (.52, 783.99), (.52, 1046.5)), .7, 2.8)], -19, 'síntese própria')
    emit('UI/lose', [seq(((0, 220), (.3, 207.65), (.6, 164.81), (.6, 110)), .8, 2.8)], -19, 'síntese própria')
    emit('UI/terminal', [seq(((0, 520), (.09, 660), (.18, 990)), .13, .7)], -24, 'síntese própria')
    emit('UI/beep', [seq(((0, 1180),), .05, .14)], -24, 'síntese própria')
    emit('UI/hit', [fade(tone(.09, 1500, .001, .014), .0005, .01)], -26, 'síntese própria')
    emit('UI/head', [modal(.3, [1850, 2790, 4300], [.06, .045, .02], [.6, .4, .2], 21, .0, .3)], -23, 'síntese própria')
    emit('UI/kill', [seq(((0, 620), (.06, 930)), .08, .4)], -23, 'síntese própria')
