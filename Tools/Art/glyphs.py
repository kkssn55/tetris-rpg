"""Starlit 13. Original bitmap Hangul constructed from reusable letter strokes."""
from pixels import Canvas

WHITE = 'ffffff'
INITIAL = 'ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ'
MIDDLE = 'ㅏㅐㅑㅒㅓㅔㅕㅖㅗㅘㅙㅚㅛㅜㅝㅞㅟㅠㅡㅢㅣ'
FINAL = ' ㄱㄲㄳㄴㄵㄶㄷㄹㄺㄻㄼㄽㄾㄿㅀㅁㅂㅄㅅㅆㅇㅈㅊㅋㅌㅍㅎ'
PAIRS = dict(zip('ㄲㄸㅃㅆㅉㄳㄵㄶㄺㄻㄼㄽㄾㄿㅀㅄ',
                 ('ㄱㄱ','ㄷㄷ','ㅂㅂ','ㅅㅅ','ㅈㅈ','ㄱㅅ','ㄴㅈ','ㄴㅎ','ㄹㄱ','ㄹㅁ',
                  'ㄹㅂ','ㄹㅅ','ㄹㅌ','ㄹㅍ','ㄹㅎ','ㅂㅅ')))
MIXED = {'ㅘ':'ㅗㅏ','ㅙ':'ㅗㅐ','ㅚ':'ㅗㅣ','ㅝ':'ㅜㅓ','ㅞ':'ㅜㅔ','ㅟ':'ㅜㅣ','ㅢ':'ㅡㅣ'}

def initial(a, c, l, t, r, b):
    x, y = (l+r)//2, (t+b)//2
    def line(*pts):
        a.line(WHITE, *pts)
    if c in PAIRS:
        first, second = PAIRS[c]
        initial(a, first, l,t,x-1,b)
        initial(a, second, x+1,t,r,b)
    elif c == 'ㄱ': line(l,t,r,t,r,b)
    elif c == 'ㄴ': line(l,t,l,b,r,b)
    elif c == 'ㄷ': line(r,t,l,t,l,b,r,b)
    elif c == 'ㄹ': line(l,t,r,t,r,y,l,y,l,b,r,b)
    elif c == 'ㅁ': line(l,t,r,t,r,b,l,b,l,t)
    elif c == 'ㅂ':
        line(l,t,l,b,r,b,r,t)
        line(l,y,r,y)
    elif c in 'ㅅㅈㅊ':
        start = t
        if c == 'ㅊ':
            line(x-1,t,x+1,t)
            start += 2
        if c != 'ㅅ':
            line(l,start,r,start)
        m = start + max(0,(b-start)//3)
        line(x,start,x,m,l,b)
        line(x,m,r,b)
    elif c == 'ㅇ':
        line(l+1,t,r-1,t,r,t+1,r,b-1,r-1,b,l+1,b,l,b-1,l,t+1,l+1,t)
    elif c == 'ㅋ':
        line(l,t,r,t,r,b)
        line(l,y,r,y)
    elif c == 'ㅌ':
        line(r,t,l,t,l,b,r,b)
        line(l,y,r,y)
    elif c == 'ㅍ':
        line(l,t,r,t)
        line(l,b,r,b)
        line(l+1,t,l+1,b)
        line(r-1,t,r-1,b)
    elif c == 'ㅎ':
        if b-t <= 5:
            line(x,t,x+1,t)
            line(l,t+1,r,t+1)
            initial(a,'ㅇ',l+1,b-2,r-1,b)
        else:
            line(x-1,t,x+1,t)
            line(l,t+2,r,t+2)
            initial(a,'ㅇ',l+(r-l>5),t+4,r-(r-l>5),b)
    else:
        raise ValueError(c)

def horizontal(a,c,l,y,r):
    x = (l+r)//2
    a.line(WHITE,l,y,r,y)
    if c != 'ㅡ':
        end = y-(1 if y==6 else 2) if c in 'ㅗㅛ' else y+2
        for dx in ([-2,2] if c in 'ㅛㅠ' else [0]):
            a.line(WHITE,x+dx,y,x+dx,end)

def vertical(a, c, b):
    stem = 8 if c in 'ㅏㅑㅐㅒ' else 10
    if c in 'ㅔㅖ': stem=9
    if c == 'ㅣ': stem=11
    if c in 'ㅔㅖㅐㅒ': a.line(WHITE,12,0,12,b)
    a.line(WHITE,stem,0,stem,b)
    if c == 'ㅣ': return
    arm = 12 if c in 'ㅏㅑ' else (10 if c in 'ㅐㅒ' else 7)
    for dy in ([-1,1] if c in 'ㅑㅒㅕㅖ' else [0]):
        y=b//2+dy
        a.line(WHITE,stem,y,arm,y)

def hangul(char):
    n = ord(char)-0xac00
    onset, v, tail = INITIAL[n//588], MIDDLE[(n//28)%21], FINAL[n%28]
    has_tail = tail != ' '
    a = Canvas(13,13)
    if v in 'ㅗㅛㅜㅠㅡ':
        above = v in 'ㅗㅛ'
        bottom = (3 if above and onset not in 'ㅎㄹㅊ' else 4) if has_tail else 6
        initial(a, onset, 2,0,10,bottom)
        y = 6 if has_tail else bottom + (3 if above else 2)
        horizontal(a,v,0,y,12)
        tail_y = y+(3 if v in 'ㅜㅠ' else 2)
    elif v in MIXED:
        h,vv = MIXED[v]
        short = vv in 'ㅓㅔㅏㅐ'
        r = 6 if short else 8
        bottom = 4 if has_tail else 7
        initial(a,onset,0,0,r-1,bottom)
        horizontal(a,h,0,bottom+(3 if h=='ㅗ' else 2),r)
        vertical(a,vv,7 if has_tail else 12)
        tail_y = 9
    else:
        initial(a,onset,0,0 if has_tail else 2,5,6 if has_tail else 10)
        vertical(a,v,6 if has_tail else 12)
        tail_y = 8
    if has_tail:
        if tail == 'ㄹ': tail_y = min(tail_y,8)
        inset = 3 if tail == 'ㅇ' else 1
        initial(a,tail,inset,tail_y,12-inset,12)
    return a

# Rows are written as 5-bit masks, top to bottom.
LATIN = {
    '0': [14,17,19,21,25,17,14], '1':[4,12,4,4,4,4,14],
    '2':[14,17,1,2,4,8,31], '3':[30,1,1,14,1,1,30],
    '4':[2,6,10,18,31,2,2], '5':[31,16,16,30,1,1,30],
    '6':[6,8,16,30,17,17,14], '7':[31,1,2,4,8,8,8],
    '8':[14,17,17,14,17,17,14], '9':[14,17,17,15,1,2,12],
    'A':[14,17,17,31,17,17,17], 'B':[30,17,17,30,17,17,30],
    'C':[14,17,16,16,16,17,14], 'D':[30,17,17,17,17,17,30],
    'E':[31,16,16,30,16,16,31], 'F':[31,16,16,30,16,16,16],
    'G':[14,17,16,23,17,17,15], 'H':[17,17,17,31,17,17,17],
    'I':[14,4,4,4,4,4,14], 'J':[7,2,2,2,2,18,12],
    'K':[17,18,20,24,20,18,17], 'L':[16,16,16,16,16,16,31],
    'M':[17,27,21,21,17,17,17], 'N':[17,25,21,19,17,17,17],
    'O':[14,17,17,17,17,17,14], 'P':[30,17,17,30,16,16,16],
    'Q':[14,17,17,17,21,18,13], 'R':[30,17,17,30,20,18,17],
    'S':[15,16,16,14,1,1,30], 'T':[31,4,4,4,4,4,4],
    'U':[17,17,17,17,17,17,14], 'V':[17,17,17,17,17,10,4],
    'W':[17,17,17,21,21,21,10], 'X':[17,17,10,4,10,17,17],
    'Y':[17,17,10,4,4,4,4], 'Z':[31,1,2,4,8,16,31],
    '+':[0,4,4,31,4,4,0], '-':[0,0,0,31,0,0,0], '/':[1,1,2,4,8,16,16],
    '.':[0,0,0,0,0,12,12], ':':[0,12,12,0,12,12,0], '!':[4,4,4,4,4,0,4],
    '?':[14,17,1,2,4,0,4], '%':[17,1,2,4,8,16,17], '×':[0,17,10,4,10,17,0],
    '·':[0,0,0,4,0,0,0], '>':[0,8,4,2,4,8,0], '<':[0,2,4,8,4,2,0]
}

def glyph(c):
    if '가' <= c <= '힣': return hangul(c)
    a = Canvas(5,7)
    for j,row in enumerate(LATIN[c]):
        for i in range(5):
            if row & (16>>i):
                a.dot(WHITE,i,j)
    return a
