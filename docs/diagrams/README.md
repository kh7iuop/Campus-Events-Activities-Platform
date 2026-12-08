# Diagrams

Seven PNGs, drawn by `diagrams.py` (pure Pillow, no Graphviz needed):

| File | What it shows |
| --- | --- |
| `01-use-case.png` | Actors and use cases (Student, Organizer, Admin) |
| `02-erd.png` | Chen-style ERD: entities, relationship diamonds, attribute ellipses, 1/M |
| `03-schema.png` | Physical table schema: columns, PK/FK, types, nullability |
| `04-class.png` | Class diagram: Core models and services, Data, Web controllers |
| `05-sequence-register.png` | Student registers for an event |
| `06-sequence-publish-event.png` | Organizer publishes an event |
| `07-architecture.png` | One-block architecture: frontend, backend, database |

## Regenerate

```bash
pip install pillow
python diagrams.py
```

Writes all seven PNGs into the current directory.

The earlier Graphviz `.dot` sources were retired: the diagrams are now drawn
directly by `diagrams.py`, so there is one source of truth instead of two.
