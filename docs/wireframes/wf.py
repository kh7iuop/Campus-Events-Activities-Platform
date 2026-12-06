import subprocess,os
def box(x,y,w,h,label='',fill='#f3f3f3',r=6,fs=12,bold=False,anchor='middle'):
    FW = 'font-weight="bold"' if bold else ''
    tx = x+w/2 if anchor=='middle' else x+8
    t=f'<text x="{tx}" y="{y+h/2+4}" text-anchor="{anchor}" font-size="{fs}" fill="#444" {FW}>{label}</text>' if label else ''
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" fill="{fill}" stroke="#9a9a9a"/>{t}'
def lines(x,y,w,n,gap=14): return ''.join(f'<rect x="{x}" y="{y+i*gap}" width="{w if i<n-1 else w*0.6}" height="6" rx="3" fill="#cfcfcf"/>' for i in range(n))
def screen(ox,oy,title,body,w=520,h=420):
    s=f'<text x="{ox}" y="{oy-10}" font-size="15" font-weight="bold">{title}</text>'
    s+=box(ox,oy,w,h,'', '#fff',10)+box(ox,oy,w,34,'', '#e6e6e6',10)
    s+=box(ox+12,oy+9,70,16,'Logo',fs=10)+box(ox+w-150,oy+9,60,16,'Log in',fs=10)+box(ox+w-80,oy+9,68,16,'Sign up',fs=10,fill='#cfcfcf')
    return s+body(ox,oy+34,w)
def card(x,y,w=150,h=130): return box(x,y,w,60,'cover',fill='#dcdcdc')+box(x,y+60,w,h-60,'')+lines(x+10,y+72,w-20,3)
def home(ox,oy,w):
    s=f'<text x="{ox+w/2}" y="{oy+50}" text-anchor="middle" font-size="20" font-weight="bold" fill="#444">Find what\'s happening</text>'
    s+=box(ox+110,oy+68,w-220,28,'Search events...',fs=11,r=14)
    s+=''.join(box(ox+130+i*80,oy+108,70,18,'chip',fs=10,r=9) for i in range(4))
    s+=f'<text x="{ox+20}" y="{oy+160}" font-size="13" fill="#444">Upcoming events</text>'
    s+=''.join(card(ox+20+i*165,oy+170) for i in range(3))+''.join(card(ox+20+i*165,oy+310,h=90) for i in range(3))
    return s
def lst(ox,oy,w):
    s=box(ox+20,oy+14,150,24,'Search',fs=11)+box(ox+180,oy+14,90,24,'Category',fs=11)+box(ox+280,oy+14,80,24,'Date',fs=11)+box(ox+370,oy+14,120,24,'Seats available',fs=11)
    s+=''.join(card(ox+20+(i%3)*165,oy+56+(i//3)*150) for i in range(6))
    s+=box(ox+w/2-60,oy+355,120,18,'1  2  3  pager',fs=10)
    return s
def det(ox,oy,w):
    s=box(ox+20,oy+14,320,110,'big cover',fill='#dcdcdc')+f'<text x="{ox+20}" y="{oy+150}" font-size="16" font-weight="bold" fill="#444">Event title</text>'+lines(ox+20,oy+165,320,6)
    s+=box(ox+360,oy+14,140,200,'')+lines(ox+370,oy+28,120,2)+lines(ox+370,oy+62,120,2)+lines(ox+370,oy+96,120,2)+box(ox+370,oy+130,120,8,'',r=4)+box(ox+370,oy+160,120,34,'Register',fill='#cfcfcf',bold=True)
    return s
def form(ox,oy,w):
    s=f'<text x="{ox+20}" y="{oy+30}" font-size="16" font-weight="bold" fill="#444">Create event</text>'
    for i,l in enumerate(['Title','Description','Venue | Category','Start | End','Capacity']): s+=f'<text x="{ox+20}" y="{oy+56+i*52}" font-size="10" fill="#666">{l}</text>'+box(ox+20,oy+62+i*52,w-40,26 if i!=1 else 26,'',r=5)
    s+=box(ox+w-180,oy+330,70,26,'Cancel')+box(ox+w-100,oy+330,80,26,'Create draft',fill='#cfcfcf',fs=11)
    return s
def dash(ox,oy,w):
    s=''.join(box(ox+20+i*122,oy+16,112,60,['Users','Events','Upcoming','Registrations'][i],fs=11) for i in range(4))
    s+=box(ox+20,oy+96,230,150,'Top events (bars)')+box(ox+260,oy+96,230,150,'Events by category')
    s+=box(ox+20,oy+262,470,90,'Users / moderation links')
    return s
def myreg(ox,oy,w):
    s=f'<text x="{ox+20}" y="{oy+30}" font-size="16" font-weight="bold" fill="#444">My registrations</text>'
    for i in range(4): s+=box(ox+20,oy+50+i*74,w-40,62,'')+box(ox+32,oy+60+i*74,42,42,'date',fs=9)+lines(ox+90,oy+70+i*74,230,3)+box(ox+w-130,oy+68+i*74,80,22,'Registered',fs=10,r=11)
    return s
svg='<svg xmlns="http://www.w3.org/2000/svg" width="1160" height="1440" font-family="Helvetica,Arial"><rect width="100%" height="100%" fill="white"/><text x="580" y="34" text-anchor="middle" font-size="22">Low-fidelity wireframes (desktop)</text>'
svg+=screen(40,80,'1. Home',home)+screen(600,80,'2. Events list + filters',lst)
svg+=screen(40,560,'3. Event details',det)+screen(600,560,'4. My registrations (student)',myreg)
svg+=screen(40,1010,'5. Organizer: create / edit event',form,h=380)+screen(600,1010,'6. Admin dashboard',dash,h=380)
svg+='</svg>'
open('wireframes.svg','w').write(svg)
subprocess.run(['google-chrome','--headless=new','--no-sandbox','--disable-gpu','--hide-scrollbars','--window-size=1160,1440','--screenshot=wireframes.png','file://'+os.path.abspath('wireframes.svg')],capture_output=True)
