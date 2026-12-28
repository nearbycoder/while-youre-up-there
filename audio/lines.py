#!/usr/bin/env python3
"""Every spoken line, grouped by what sets it off. Run it to write lines.json, which the recorder and the game both read."""
import json, os
L = {
# ---- the phone. She calls; the later ones only once you are further up.
'wife_early': ["Hey, while you're up there, can you check the gutters?", "Are you still working on that?", "It's just the one bulb, right?", "Do we need milk? I'm asking because you've been out a while.",
  "I told my sister five minutes, so.", "Did you take the good ladder? Don't scratch the good ladder.", "The kids want to know where you are. I said the roof. Is it the roof?", "Honey, there's a man on the news climbing a billboard. He has your shorts."],
'wife_mid': ["My dad said he could've done it.", "Do you want me to call someone?", "I put your dinner in the microwave. And then I ate it.", "Are you at a carnival? I can hear a carnival.", "Is that a boat? Doug, why is there a boat?",
  "I found another ladder in the garage. It's taller. Should I have said something?", "I watched a video. The man in the video did it in forty seconds.", "You left the porch light on. Well. That's sort of the whole thing, isn't it."],
'wife_high': ["You sound windy.", "Okay, I'm going up to bed. Don't wake me when you come in.", "I'm looking at it right now and it's still off.", "The power company called. They said there's a man on their tower. I said I'd ask.", "If it's too hard, just say it's too hard.", "Bring a jacket next time."],
'wife_again': ["You hung up on me.", "I think we got cut off. You were saying nothing.", "Me again."],
'wife_fall': ["I heard yelling. Was that you?", "Something metal just went past the kitchen window.", "Were you just on the roof next door? And then not?", "That sounded expensive."],
'wife_bulb': ["Oh, perfect! Can you bring the ladder back down?"],
'wife_end': ["You're back! That took a while. Oh. While you're down there, the garage light's out too."],
# ---- Gary
'gary_hello': ["Evening, neighbor.", "Oh, hey Doug. Lightbulb, huh.", "Beautiful night for it.", "Took the stairs. You know there's stairs, right?", "I'd offer you a beer, but you've got your hands full.", "Didn't see you there. That's a lie, I've been watching the whole time."],
'gary_watch': ["Little more to the left.", "You know they make taller ladders.", "I'd have gone the other way.", "Careful.", "That's going to slide.", "Three points of contact, Doug. That's one.", "You want your feet further out. No. Other further.", "I had a ladder like that. Sold it.", "Lefty loosey. That's for later.", "Is that how you're holding it? No, no. You do you.", "My cousin fell off one of those. He's fine. He's shorter."],
'gary_fall': ["Whoops.", "Ooh. That's a long way.", "And there he goes.", "See, I'd have held on.", "You were so close, too.", "I'll see you when you get back up.", "Gravity, huh.", "Well, now you know where the bottom is."],
'gary_ladder': ["Your ladder's leaving.", "Oh, it's really going.", "You weren't using that, were you?", "That's going to be somebody's ladder now.", "It'll stop. Eventually. Everything does."],
'gary_places': ["Welcome downtown. Watch the traffic. It isn't watching you.", "None of this is bolted down. I asked.", "You have to be this tall to ride. The ladder's fine. It's you.", "Harbor's on a mountain. I don't ask questions, Doug.", "They built this place to keep people with ladders out. That's a true fact.", "Cold up here. Good for the beer.", "Big metal pole, thunderstorm, big metal ladder. What do I know.", "Huh. You actually made it. That bulb's the wrong size, though."],
'gary_end': ["You know they've got LED ones now. Last twenty years."],
'gary_hoa': ["Got a complaint from the association. About all of this.", "Association says ladders can't be visible from the street.", "I'm supposed to measure something. I'm just going to look."],
# ---- her father
'walt': ["In my day we stood on a chair.", "Put her back on. No. Actually, put me on with the ladder.", "I told her to marry the electrician.", "You're holding it wrong. I can hear it."],
# ---- the inspector
'pam_hello': ["Occupational safety. Don't mind me.", "I'm not here to stop you. I'm here to write it down."],
'pam_note': ["No helmet.", "No harness.", "Is that footwear closed at the heel? It is not enough.", "That is not a rated anchor point.", "Working at height. Considerable height.", "Standing on the top rung. It says not to. It's printed on the rung.", "That's a violation. That's also a violation.", "I've run out of form."],
# ---- the man himself
'doug_start': ["Five minutes. In and out."],
'doug_fall': ["Oh no. No no no no no.", "I'm fine. Nobody saw that.", "Okay. That's okay.", "My back.", "I liked it up there."],
'doug_lost': ["Hey. Hey! Come back here.", "Where are you going?", "That's my ladder.", "Please don't. Please don't. Oh, it did."],
'doug_up': ["Ha! Still got it.", "That's my good knee.", "Look at that view. Don't look at that view.", "Nice and easy.", "Who puts a lightbulb up here?"],
'doug_wrong': ["It's the wrong size. Of course it's the wrong size.", "Other pocket. It's in the other pocket."],
'doug_bulb': ["Come on. Come on, little guy.", "Don't drop it. Don't you drop it."],
'doug_done': ["There. Five minutes."],
}
WHO = lambda k: k.split('_')[0]
if __name__ == '__main__':
    out = []
    for k, v in L.items():
        for i, t in enumerate(v): out.append(dict(id=f'{k}_{i}', who=WHO(k), set=k, text=t))
    p = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'lines.json'); json.dump(out, open(p, 'w'), indent=1, ensure_ascii=False); print(len(out), 'lines')
