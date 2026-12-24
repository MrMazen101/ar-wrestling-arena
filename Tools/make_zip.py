"""Creates the submission ZIP. Skips caches and removes the Vuforia key."""
import os,re,json,zipfile
R='D:/JohnCenaAR_Final';Z='D:/JohnCenaAR_Final/JohnCenaAR_Submission.zip'
top={'Library','Temp','Logs','obj','UserSettings','Builds','build','AgentScripts','QCAR','.utmp'}
cfg=open(R+'/AR_JohnCena/Assets/Resources/VuforiaConfiguration.asset',encoding='utf-8').read()
key=re.search(r'vuforiaLicenseKey: *(\S+)',cfg);key=key.group(1).encode() if key else b''
n=0
with zipfile.ZipFile(Z,'w',zipfile.ZIP_DEFLATED,compresslevel=1) as z:
    for d,ds,fs in os.walk(R):
        rel=os.path.relpath(d,R).replace('\\','/')
        if rel=='.':ds[:]=[x for x in ds if x!='BuildLogs']
        if rel=='AR_JohnCena':ds[:]=[x for x in ds if x not in top]
        for f in fs:
            if f=='JohnCenaAR_Submission.zip':continue
            p=d+'/'+f;a='JohnCenaAR_Final/'+('' if rel=='.' else rel+'/')+f
            if f.endswith(('.apk','.mp4','.tgz','.png','.jpg','.pdf','.unitypackage')):z.write(p,a,zipfile.ZIP_STORED);n+=1;continue
            b=open(p,'rb').read()
            if f=='VuforiaConfiguration.asset':b=re.sub(rb'(vuforiaLicenseKey:)[^\r\n]*',rb'\1 ',b)
            if a.endswith('Packages/manifest.json') or a.endswith('Packages/packages-lock.json'):
                j=json.loads(b);j['dependencies'].pop('com.unity.pipeline',None);b=json.dumps(j,indent=2).encode()
            z.writestr(a,b);n+=1
with zipfile.ZipFile(Z) as z:
    bad=[i.filename for i in z.infolist() if key and not i.filename.endswith(('.tgz','.mp4','.apk')) and key in z.read(i)]
    names=z.namelist()
print('files',n,'MB',round(os.path.getsize(Z)/1e6),'key found in:',bad or 'none')
for want in('ARJohnCenaScene.unity','ARJohnCenaDemo.unity','JohnCenaDB.dat','JohnCenaDB.xml','JohnCenaAR.apk','JohnCenaAR_Demo.mp4','Defense_Guide.pdf','manifest.json','ProjectSettings.asset','TEST_REPORT.md','AR_JohnCena_Target.png'):print(want,any(x.endswith(want) for x in names))
print('commercial song included:',any(x.lower().endswith(('.mp3','.mpeg')) for x in names));print('new scripts:',all(any(x.endswith('Scripts/'+n) for x in names) for n in('WrestlerAnimator.cs','ArenaInteraction.cs','ChampionAnimator.cs','RefereeController.cs')))
print('cache folders:',any('/Library/' in x or '/Temp/' in x for x in names))
