"""The places a Plynling stands in, by key (a thème's key without « cos.theme. »), the default first.
Each is a function of the frame (0-15) returning a kit.Canvas. A theme file holds a few places."""
from places import fields, groves, heights, rooms, shores, skies, woods

PLACES = {**woods.PLACES, **shores.PLACES, **skies.PLACES, **rooms.PLACES, **groves.PLACES, **fields.PLACES, **heights.PLACES}
