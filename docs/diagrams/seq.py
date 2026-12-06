import html,sys,subprocess
def seq(title, actors, msgs, out):
    W=190; X0=100; n=len(actors); width=X0*2+W*(n-1); top=110; step=52
    h=top+step*(len(msgs)+1)+60
    s=[f'<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{h}" font-family="Helvetica,Arial,sans-serif"><rect width="100%" height="100%" fill="white"/>',
       f'<text x="{width/2}" y="38" text-anchor="middle" font-size="22">{html.escape(title)}</text>',
       '<defs><marker id="a" markerWidth="10" markerHeight="10" refX="9" refY="5" orient="auto"><path d="M0,0 L10,5 L0,10 z" fill="#333"/></marker><marker id="b" markerWidth="10" markerHeight="10" refX="9" refY="5" orient="auto"><path d="M0,0 L10,5 L0,10" fill="none" stroke="#333"/></marker></defs>']
    xs=[X0+i*W for i in range(n)]
    cols=['#e8e2ff','#dff3ff','#d8f5e6','#fff0d6','#ffe0ec']
    for i,a in enumerate(actors):
        s.append(f'<rect x="{xs[i]-70}" y="60" width="140" height="38" rx="8" fill="{cols[i%5]}" stroke="#555"/><text x="{xs[i]}" y="84" text-anchor="middle" font-size="13" font-weight="bold">{html.escape(a)}</text>')
        s.append(f'<line x1="{xs[i]}" y1="98" x2="{xs[i]}" y2="{h-30}" stroke="#999" stroke-dasharray="5,5"/>')
    y=top+20
    for i,(f,t,txt,kind) in enumerate(msgs,1):
        label=f'{i}. {txt}'
        if f==t:
            x=xs[f]; s.append(f'<path d="M{x},{y-12} h42 v24 h-42" fill="none" stroke="#333" marker-end="url(#a)"/><text x="{x+50}" y="{y+4}" font-size="12">{html.escape(label)}</text>')
        else:
            x1,x2=xs[f],xs[t]; dash=' stroke-dasharray="6,4"' if kind=='r' else ''
            s.append(f'<line x1="{x1}" y1="{y}" x2="{x2+(-3 if x2>x1 else 3)}" y2="{y}" stroke="#333"{dash} marker-end="url(#{"b" if kind=="r" else "a"})"/>')
            s.append(f'<text x="{(x1+x2)/2}" y="{y-7}" text-anchor="middle" font-size="12">{html.escape(label)}</text>')
        y+=step
    s.append('</svg>')
    open(out+'.svg','w').write('\n'.join(s))
    subprocess.run(['google-chrome','--headless=new','--no-sandbox','--disable-gpu','--hide-scrollbars',f'--window-size={width},{h}','--screenshot='+out+'.png','file://'+__import__('os').path.abspath(out+'.svg')],capture_output=True)

seq('Sequence Diagram 1 - Student registers for an event',
 ['Student (Browser)','EventsApiController','RegistrationService','AppDbContext','SQL Server'],
 [(0,0,'Click "Register" (fetch POST /api/events/{id}/registration)','c'),
  (0,1,'POST with auth cookie (SameSite=Strict)','c'),
  (1,2,'RegisterAsync(actor, eventId)','c'),
  (2,3,'Load event + its registrations','c'),(3,4,'SELECT Events, EventRegistrations','c'),(4,3,'rows','r'),(3,2,'Event','r'),
  (2,2,'Check: actor is Student','c'),
  (2,2,'Check: published, not cancelled, not ended','c'),
  (2,2,'Check: not already registered, seats remaining','c'),
  (2,3,'Add / re-activate registration, SaveChanges','c'),(3,4,'INSERT/UPDATE (unique EventId+StudentId guard)','c'),(4,3,'ok','r'),
  (2,1,'ServiceResult.Ok("You are registered")','r'),
  (1,0,'200 OK + remaining seats (or 409 with reason)','r'),
  (0,0,'JavaScript updates the button and seat counter','c')],'sequence-register')

seq('Sequence Diagram 2 - Login',
 ['User (Browser)','AuthController','AuthService','AppDbContext','SQL Server'],
 [(0,1,'fetch POST /api/auth/login (JSON: email, password)','c'),
  (1,1,'Read JSON body','c'),
  (1,2,'LoginAsync(email, password)','c'),
  (2,3,'Find user by normalised email (+Role)','c'),(3,4,'SELECT Users JOIN Roles','c'),(4,3,'row','r'),(3,2,'User','r'),
  (2,2,'PasswordHasher.VerifyHashedPassword (PBKDF2)','c'),
  (2,2,'Reject if inactive or wrong password (generic message)','c'),
  (2,1,'ServiceResult<User>','r'),
  (1,1,'Build claims (id, name, email, role) and SignInAsync','c'),
  (1,0,'200 JSON user + HttpOnly auth cookie','r'),
  (0,1,'Next fetch calls carry cookie; [Authorize(Roles)] enforces role','c')],'sequence-login')

seq('Sequence Diagram 3 - Organizer creates and publishes an event',
 ['Organizer (Browser)','EventsApiController','EventService','AppDbContext','SQL Server'],
 [(0,1,'fetch POST /api/manage/events (JSON)','c'),
  (1,2,'CreateAsync(actor, input)','c'),
  (2,2,'Check role is Organizer/Admin','c'),
  (2,2,'Validate title, description, venue, dates, capacity, category','c'),
  (2,3,'Add Event (Status = Draft, OrganizerId = actor)','c'),(3,4,'INSERT Events','c'),(4,3,'ok','r'),
  (2,1,'Ok("created as a draft")','r'),(1,0,'200 JSON + success toast, page goes to My events','r'),
  (0,1,'fetch POST /api/manage/events/{id}/publish','c'),
  (1,2,'PublishAsync(actor, id)','c'),
  (2,2,'Owner or Admin? not cancelled / ended / already published?','c'),
  (2,3,'Status = Published','c'),(3,4,'UPDATE Events','c'),
  (1,0,'Event now visible to students','r')],'sequence-create-event')
