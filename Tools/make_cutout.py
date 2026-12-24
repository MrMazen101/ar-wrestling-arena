import cv2,numpy as np,sys
src=cv2.imread(sys.argv[1]);x0,y0,x1,y1=530,215,1000,1035
im=src[y0:y1,x0:x1].copy();h,w=im.shape[:2]
P=lambda pts:np.array([[x-x0,y-y0] for x,y in pts],np.int32)
# generous outline of the figure: everything outside is certain background
outer=P([(800,232),(850,225),(890,262),(950,300),(962,375),(958,450),(905,468),(898,520),(890,552),(872,565),(868,640),(862,720),(872,775),(895,850),(908,930),(925,1036),(655,1036),(662,930),(676,835),(700,822),(640,832),(650,800),(622,850),(612,888),(575,888),(564,850),(580,800),(610,755),(655,700),(662,650),(660,560),(690,530),(715,505),(700,450),(700,395),(735,366),(800,372),(808,430),(806,480),(828,440),(830,330),(800,265)])
inner=P([(815,250),(850,245),(885,290),(940,320),(945,380),(935,430),(905,440),(890,440),(885,510),(860,540),(850,640),(848,720),(860,780),(880,850),(895,940),(905,1036),(690,1036),(690,930),(705,840),(705,790),(700,740),(690,640),(680,600),(690,555),(730,525),(735,490),(715,450),(718,400),(745,382),(785,388),(795,430),(790,480),(815,490),(845,440),(845,330),(820,280)])
arm=P([(680,660),(690,720),(640,790),(610,860),(595,870),(580,850),(600,800),(630,750),(668,690)])
m=np.full((h,w),cv2.GC_BGD,np.uint8);cv2.fillPoly(m,[outer],cv2.GC_PR_FGD)
c=np.zeros((h,w),np.uint8);cv2.fillPoly(c,[inner,arm],1);c=cv2.erode(c,np.ones((9,9)));m[c>0]=cv2.GC_FGD
cv2.fillPoly(m,[P([(711,400),(713,388),(722,378),(745,372),(782,376),(796,392),(798,430),(715,430)])],cv2.GC_FGD)
cv2.fillPoly(m,[P([(652,800),(668,772),(694,738),(700,768),(702,784),(700,797),(656,815)]),P([(713,500),(720,500),(720,524),(713,526)])],cv2.GC_BGD)
b,f=np.zeros((1,65)),np.zeros((1,65));cv2.grabCut(im,m,None,b,f,8,cv2.GC_INIT_WITH_MASK)
a=((m==1)|(m==3)).astype(np.uint8)
n,l,s,_=cv2.connectedComponentsWithStats(a);a=(l==1+s[1:,4].argmax()).astype(np.uint8)*255
a=cv2.morphologyEx(a,cv2.MORPH_OPEN,np.ones((3,3)));a=cv2.erode(a,np.ones((3,3)))
big=cv2.resize(im,None,fx=2,fy=2,interpolation=cv2.INTER_LANCZOS4)
A=cv2.GaussianBlur(cv2.resize(a,None,fx=2,fy=2,interpolation=cv2.INTER_CUBIC),(0,0),2.2)
A=np.clip((A.astype(float)-90)*255/120,0,255).astype(np.uint8)
# bleed edge colour outward so mipmaps have no dark halo
fill=cv2.inpaint(im,(cv2.erode(a,np.ones((3,3)))==0).astype(np.uint8),5,cv2.INPAINT_TELEA);fill=cv2.resize(fill,(big.shape[1],big.shape[0]))
t=(A/255.)[...,None];rgb=(big*t+fill*(1-t)).astype(np.uint8)
cv2.imwrite(sys.argv[2],np.dstack([rgb,A]))
bg=np.zeros_like(big);bg[:]=(200,60,200);cv2.imwrite(sys.argv[3],(rgb*t+bg*(1-t)).astype(np.uint8));print(big.shape)
