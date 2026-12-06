# Use case diagram with stick-man actors on both sides (left: Guest, Student / right: Organizer, Administrator).
# Run: python usecase.py  (needs matplotlib)  ->  usecase.png
import matplotlib; matplotlib.use('Agg')
import matplotlib.pyplot as plt
from matplotlib.patches import Ellipse, Rectangle, Circle
fig, ax = plt.subplots(figsize=(16, 10.5), dpi=150); ax.set_xlim(0, 160); ax.set_ylim(0, 105); ax.axis('off')
ax.text(80, 101, 'Use Case Diagram - Campus Events Platform', ha='center', fontsize=20, fontweight='bold')
ax.add_patch(Rectangle((26, 2), 108, 93, fill=False, ec='#7c5cff', lw=2.2, zorder=1))
ax.text(80, 91.5, 'Campus Events Platform', ha='center', fontsize=14, color='#5b3fd4', fontweight='bold')
def uc(x, y, t, w=32, h=7.2):
    ax.add_patch(Ellipse((x, y), w, h, fc='#f4f1ff', ec='#7c5cff', lw=1.5, zorder=3)); ax.text(x, y, t, ha='center', va='center', fontsize=10, zorder=4); return (x, y, w, h)
def column(x, items, top=83, step=9.3):
    return {t: uc(x, top - i * step, t) for i, t in enumerate(items)}
LI = 'Log in / Log out'
Lc = column(46, [LI, 'Register account', 'Browse & search events', 'Filter by category,\ndate, availability', 'View event details\n(venue, date, seats left)', 'Register for event', 'Cancel registration', 'View my registrations\n& status'])
Rc = column(114, [LI, 'Create / edit event', 'Publish event', 'Cancel event', 'View attendee list', 'View admin dashboard\n(counts)', 'Moderate any event', 'Manage users\n(role, activate)', 'Manage categories'])
def actor(x, y, name, c):
    ax.add_patch(Circle((x, y + 9), 2.6, fc='white', ec=c, lw=2.2, zorder=3))
    for a, b in [((x, y + 6.4), (x, y)), ((x - 4.5, y + 4.2), (x + 4.5, y + 4.2)), ((x, y), (x - 4, y - 7)), ((x, y), (x + 4, y - 7))]:
        ax.plot([a[0], b[0]], [a[1], b[1]], color=c, lw=2.2, zorder=3, solid_capstyle='round')
    ax.text(x, y - 10.5, name, ha='center', fontsize=12, fontweight='bold', color=c)
G, S, O, A = '#6b7280', '#5b3fd4', '#2a9d62', '#d6457a'
acts = {'Guest\n(not signed in)': (12, 66, G, 'L', Lc), 'Student': (12, 24, S, 'L', Lc), 'Organizer': (148, 62, O, 'R', Rc), 'Administrator': (148, 22, A, 'R', Rc)}
for n, (x, y, c, s, col) in acts.items(): actor(x, y, n, c)
def edge(a, t):
    x, y, c, s, col = acts[a]; tx, ty, w, h = col[t]; y += 4
    ax.plot([x + (5 if s == 'L' else -5), tx - w / 2 if s == 'L' else tx + w / 2], [y, ty], color=c, lw=1.3, zorder=2)
for t in [LI, 'Register account', 'Browse & search events', 'View event details\n(venue, date, seats left)']: edge('Guest\n(not signed in)', t)
for t in [LI, 'Browse & search events', 'Filter by category,\ndate, availability', 'View event details\n(venue, date, seats left)', 'Register for event', 'Cancel registration', 'View my registrations\n& status']: edge('Student', t)
for t in [LI, 'Create / edit event', 'Publish event', 'Cancel event', 'View attendee list']: edge('Organizer', t)
for t in [LI, 'View attendee list', 'View admin dashboard\n(counts)', 'Moderate any event', 'Manage users\n(role, activate)', 'Manage categories']: edge('Administrator', t)
b, f = Lc['Browse & search events'], Lc['Filter by category,\ndate, availability']
ax.annotate('', xy=(f[0] + 18, f[1] + 3), xytext=(b[0] + 18, b[1] - 3), arrowprops=dict(arrowstyle='->', ls='--', color='#7c5cff'), zorder=5)
ax.text(f[0] + 20, (b[1] + f[1]) / 2, '<<include>>', fontsize=9, color='#5b3fd4')
plt.savefig('usecase.png', bbox_inches='tight', facecolor='white')
