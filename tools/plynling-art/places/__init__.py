"""The places a Plynling stands in, by key (a thème's key without « cos.theme. »), the default first.
Each is a function of the frame (0-15) returning a kit.Canvas. A theme file holds a few places."""
from places import banks, blooms, embers, fields, groves, heights, rooms, shores, skies, snows, stage, woods

PLACES = {**woods.PLACES, **shores.PLACES, **skies.PLACES, **rooms.PLACES, **groves.PLACES, **fields.PLACES, **heights.PLACES, **snows.PLACES,
          **embers.PLACES, **stage.PLACES, **blooms.PLACES,
          **banks.PLACES}

# By place, the colours an aura's light leaves alone: a moon, flames, lamps, windows. () for a place without any.
LIT = {key: lit for file in (woods, shores, skies, rooms, groves, fields, heights, snows, embers, stage, blooms, banks)
       for key, lit in file.LIT.items()}
