"""Copies the pictures of make.py into the game; the originals stay in git (commit d34bcba)"""
import shutil
N='Tools/Redesign/Style_Critic/build_M/new/'
for p in open(N+'list.txt').read().split('\n'): shutil.copyfile(N+p,'Assets/_Project/Art/'+p)
