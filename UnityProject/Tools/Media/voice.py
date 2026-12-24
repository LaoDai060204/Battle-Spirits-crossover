"""Create original, replaceable English placeholder lines via FFmpeg with Flite."""
import json,subprocess,pathlib
root=pathlib.Path(__file__).resolve().parents[2]/'Sound/Voice'
lines={
'Hime':('slt',1.09,'Ready for a little magic|Come shine with me|Light the way|My shield is up|What a sparkling win|You got me this time'),
'Rei':('slt',.94,'Let us begin|Rise from the deep|Break through|Hold the line|The tide has turned|A worthy rival'),
'Shion':('awb',1.12,'Time to burn bright|Awaken in flame|Blaze forward|Stand your ground|Victory is ours|My fire fades'),
'Akuto':('rms',.92,'Make your move|Answer my call|Strike now|Not so fast|As I expected|Well played'),
'Toya':('rms',1.09,'Let us battle|Spirit arise|Full power|I will block|We did it|Next time for sure'),
'Miyabi':('slt',1.01,'Shall we play|Bloom my spirit|Take flight|Guard me|A perfect finish|Till next time')}
for name,(voice,pitch,script) in lines.items():
    d=root/name;d.mkdir(exist_ok=True)
    cues=dict(zip(['start','summon','attack','guard','win','loss'],script.split('|')))
    (d/'lines.json').write_text(json.dumps(cues,indent=2)+'\n')
    for cue,text in cues.items():
        subprocess.run(['ffmpeg','-nostdin','-y','-loglevel','error','-f','lavfi','-i',f'flite=text={text}:voice={voice}','-af',f'aresample=22050,asetrate={int(22050*pitch)},aresample=22050,highpass=f=95,volume=1.45,alimiter=limit=0.94','-c:a','libvorbis','-q:a','3',str(d/(cue+'.ogg'))],check=True)
